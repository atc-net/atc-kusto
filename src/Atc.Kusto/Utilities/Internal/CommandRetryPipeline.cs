namespace Atc.Kusto.Utilities.Internal;

/// <summary>
/// Creates the pipeline that a management command runs through.
/// </summary>
/// <remarks>
/// It is created per command, because each command can have its own waits. It is never the pipeline that
/// queries use: that one retries every transient error, after some of which a command may already have run.
/// </remarks>
internal static class CommandRetryPipeline
{
    /// <summary>
    /// The name Kusto gives the error of a command that it rejected before running it.
    /// </summary>
    private const string RejectedCommandErrorName = "ControlCommandThrottledException";

    /// <summary>
    /// Creates a pipeline that retries a command the cluster throttled before running it, once per wait.
    /// </summary>
    /// <param name="throttledRetryDelays">How long to wait before each retry.</param>
    /// <param name="timeProvider">The clock behind the waits.</param>
    /// <param name="logger">The logger that gets a warning for each retry.</param>
    /// <returns>The pipeline, which runs the command once when there are no waits.</returns>
    public static ResiliencePipeline Create(
        IReadOnlyList<TimeSpan>? throttledRetryDelays,
        TimeProvider timeProvider,
        ILogger logger)
    {
        if (throttledRetryDelays is null ||
            throttledRetryDelays.Count == 0)
        {
            return ResiliencePipeline.Empty;
        }

        TimeSpan[] delays = [.. throttledRetryDelays];

        var retryStrategyOptions = new RetryStrategyOptions
        {
            // Never retry once the caller has cancelled.
            ShouldHandle = args => ValueTask.FromResult(
                !args.Context.CancellationToken.IsCancellationRequested &&
                args.Outcome.Exception is KustoRequestThrottledException exception &&
                IsRejectedBeforeItRan(exception)),
            MaxRetryAttempts = delays.Length,
            DelayGenerator = args => ValueTask.FromResult<TimeSpan?>(delays[args.AttemptNumber]),
            OnRetry = args =>
            {
                logger.LogRetryWarning(
                    args.Outcome.Exception?.GetLastInnerMessage() ?? "Unknown Exception",
                    args.RetryDelay.TotalSeconds,
                    args.AttemptNumber + 1,
                    delays.Length);

                return ValueTask.CompletedTask;
            },
        };

        return new ResiliencePipelineBuilder
            {
                TimeProvider = timeProvider,
            }
            .AddRetry(retryStrategyOptions)
            .Build();
    }

    /// <summary>
    /// Determines whether the cluster rejected the command before running any of it.
    /// </summary>
    /// <remarks>
    /// A script (<c>.execute database script</c>) that stops at a throttled command fails with the same exception type,
    /// after the commands before it have run. Only the error name in the body tells them apart, so an error without
    /// the known name counts as a command that may have run.
    /// </remarks>
    private static bool IsRejectedBeforeItRan(
        KustoRequestThrottledException exception)
    {
        if (string.IsNullOrEmpty(exception.ErrorMessage))
        {
            return false;
        }

        try
        {
            using var body = JsonDocument.Parse(exception.ErrorMessage);

            return body.RootElement.ValueKind == JsonValueKind.Object &&
                   body.RootElement.TryGetProperty("error", out var error) &&
                   error.ValueKind == JsonValueKind.Object &&
                   error.TryGetProperty("@type", out var type) &&
                   type.ValueKind == JsonValueKind.String &&
                   type.GetString()!.EndsWith($".{RejectedCommandErrorName}", StringComparison.Ordinal);
        }
        catch (JsonException)
        {
            return false;
        }
    }
}
namespace Atc.Kusto.Handlers.Internal;

/// <summary>
/// A simple command handler that executes a Kusto command.
/// </summary>
internal sealed class SimpleCommandHandler : IScriptHandler
{
    private readonly ResiliencePipeline resiliencePipeline;
    private readonly ICslAdminProvider adminProvider;
    private readonly IKustoCommand command;
    private readonly AtcCommandOptions commandOptions;

    public SimpleCommandHandler(
        ResiliencePipeline resiliencePipeline,
        ICslAdminProvider adminProvider,
        IKustoCommand command,
        AtcCommandOptions commandOptions)
    {
        this.resiliencePipeline = resiliencePipeline;
        this.adminProvider = adminProvider;
        this.command = command;
        this.commandOptions = commandOptions;
    }

    /// <summary>
    /// Executes the Kusto command asynchronously.
    /// </summary>
    /// <remarks>
    /// The Kusto SDK cannot cancel a control command, so <paramref name="cancellationToken"/> is checked
    /// before the command is sent, and a command that has started always runs to completion. That way
    /// the outcome the caller sees always matches what happened on the cluster. Cancelling while the
    /// handler waits to retry a throttled command stops it without sending the command again.
    /// </remarks>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    /// <exception cref="OperationCanceledException">
    /// Thrown when <paramref name="cancellationToken"/> is cancelled before the command is sent or while
    /// it waits to be retried, or the command fails while it is cancelled.
    /// </exception>
    public async Task Execute(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        using var activity = KustoDiagnostics.Source.StartActivity(
            KustoDiagnostics.ActivityNames.Command,
            ActivityKind.Client,
            default(ActivityContext));

        var commandText = command.GetQueryText();

        activity?.SetTag(KustoDiagnostics.TagNames.DbStatement, commandText);

        try
        {
            await resiliencePipeline.ExecuteAsync(
                async _ =>
                {
                    // Created for each try, so that each one gets its own client request id.
                    var clientRequestProperties = command.GetClientRequestProperties();

                    clientRequestProperties.SetCommandOptions(commandOptions);

                    using var reader = await adminProvider
                        .ExecuteControlCommandAsync(
                            databaseName: null,
                            commandText,
                            clientRequestProperties);
                },
                cancellationToken);

            activity?.SetStatus(ActivityStatusCode.Ok);
        }
        catch (Exception ex) when (CancellationExceptionUtilities.IsCancellation(ex, cancellationToken))
        {
            activity?.SetStatus(ActivityStatusCode.Error, ex.Message);
            throw CancellationExceptionUtilities.NormalizeCancellationException(ex, cancellationToken);
        }
        catch (Exception ex)
        {
            activity?.SetStatus(ActivityStatusCode.Error, ex.Message);
            throw;
        }
    }
}
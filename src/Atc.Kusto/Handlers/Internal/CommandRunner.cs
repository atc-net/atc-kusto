namespace Atc.Kusto.Handlers.Internal;

/// <summary>
/// Sends a management command, for <see cref="SimpleCommandHandler"/> and <see cref="SimpleCommandHandler{T}"/>.
/// </summary>
internal static class CommandRunner
{
    /// <summary>
    /// Sends the command and reads its result.
    /// </summary>
    /// <remarks>
    /// The Kusto SDK cannot cancel a control command, so <paramref name="cancellationToken"/> is checked
    /// before the command is sent, and a command that has started always runs to completion. That way
    /// the outcome the caller sees always matches what happened on the cluster. Cancelling during a wait
    /// to retry a throttled command stops it without sending the command again.
    /// </remarks>
    /// <typeparam name="TResult">The type of the result.</typeparam>
    /// <param name="resiliencePipeline">The pipeline that retries a throttled command.</param>
    /// <param name="adminProvider">The client that sends the command.</param>
    /// <param name="command">The command to send.</param>
    /// <param name="commandOptions">The command options.</param>
    /// <param name="readResult">Reads the result. It runs once, outside the retries, because the command has run by then.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>The value that <paramref name="readResult"/> returned.</returns>
    /// <exception cref="OperationCanceledException">
    /// Thrown when <paramref name="cancellationToken"/> is cancelled before the command is sent or while
    /// it waits to be retried, or the command fails while it is cancelled.
    /// </exception>
    public static async Task<TResult> Run<TResult>(
        ResiliencePipeline resiliencePipeline,
        ICslAdminProvider adminProvider,
        IKustoScript command,
        AtcCommandOptions commandOptions,
        Func<IDataReader, TResult> readResult,
        CancellationToken cancellationToken)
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
            using var reader = await resiliencePipeline.ExecuteAsync(
                async _ =>
                {
                    // Created for each try, so that each one gets its own client request id.
                    var clientRequestProperties = command.GetClientRequestProperties();

                    clientRequestProperties.SetCommandOptions(commandOptions);

                    return await adminProvider
                        .ExecuteControlCommandAsync(
                            databaseName: null,
                            commandText,
                            clientRequestProperties);
                },
                cancellationToken);

            var result = readResult(reader);

            activity?.SetStatus(ActivityStatusCode.Ok);

            return result;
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
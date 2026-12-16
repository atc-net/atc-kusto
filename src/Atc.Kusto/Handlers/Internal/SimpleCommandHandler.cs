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

    /// <inheritdoc />
    /// <exception cref="OperationCanceledException">
    /// Thrown when <paramref name="cancellationToken"/> is cancelled before the command is sent or while
    /// it waits to be retried, or the command fails while it is cancelled.
    /// </exception>
    public Task Execute(CancellationToken cancellationToken)
        => CommandRunner.Run(
            resiliencePipeline,
            adminProvider,
            command,
            commandOptions,
            readResult: static _ => true,
            cancellationToken);
}
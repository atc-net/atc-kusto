namespace Atc.Kusto.Handlers.Internal;

/// <summary>
/// A command handler that executes a Kusto command and returns its result.
/// </summary>
/// <typeparam name="T">The type of the result returned by the command.</typeparam>
internal sealed class SimpleCommandHandler<T> : IScriptHandler<T>
{
    private readonly ResiliencePipeline resiliencePipeline;
    private readonly ICslAdminProvider adminProvider;
    private readonly IKustoCommand<T> command;
    private readonly JsonSerializerOptions serializerOptions;
    private readonly AtcCommandOptions commandOptions;

    public SimpleCommandHandler(
        ResiliencePipeline resiliencePipeline,
        ICslAdminProvider adminProvider,
        IKustoCommand<T> command,
        JsonSerializerOptions serializerOptions,
        AtcCommandOptions commandOptions)
    {
        this.resiliencePipeline = resiliencePipeline;
        this.adminProvider = adminProvider;
        this.command = command;
        this.serializerOptions = serializerOptions;
        this.commandOptions = commandOptions;
    }

    /// <inheritdoc />
    /// <exception cref="OperationCanceledException">
    /// Thrown when <paramref name="cancellationToken"/> is cancelled before the command is sent or while
    /// it waits to be retried, or the command fails while it is cancelled.
    /// </exception>
    public Task<T?> Execute(CancellationToken cancellationToken)
        => CommandRunner.Run(
            resiliencePipeline,
            adminProvider,
            command,
            commandOptions,
            readResult: reader => command.ReadResult(reader, serializerOptions),
            cancellationToken);
}
namespace Atc.Kusto;

/// <summary>
/// Runs several management commands in one call, with <c>.execute database script</c>.
/// Returns one <see cref="KustoDatabaseScriptCommandResult"/> per command that was run.
/// </summary>
/// <remarks>
/// <para>
/// <paramref name="Script"/> is sent to the cluster as it is, so never put user input in it.
/// </para>
/// <para>
/// The commands run in order and are not rolled back when a later one fails, so use commands that can be run again,
/// such as <c>.create-merge table</c>. <c>.show</c> commands are not run; they are reported as <c>Skipped</c>.
/// </para>
/// </remarks>
/// <param name="Script">The management commands. Empty lines and comments between them are allowed.</param>
/// <param name="ErrorMode">What to do when a command in the script fails. Default is to stop and throw.</param>
public sealed record KustoDatabaseScriptCommand(
    string Script,
    KustoScriptErrorMode ErrorMode = KustoScriptErrorMode.ThrowOnErrors)
    : KustoCommand<KustoDatabaseScriptCommandResult>
{
    /// <inheritdoc />
    /// <exception cref="InvalidOperationException">
    /// Thrown when <see cref="Script"/> is empty or <see cref="ErrorMode"/> is not a defined value.
    /// </exception>
    public override string GetQueryText()
    {
        if (string.IsNullOrWhiteSpace(Script))
        {
            throw new InvalidOperationException($"{nameof(Script)} must have at least one command.");
        }

        var properties = ErrorMode switch
        {
            KustoScriptErrorMode.ThrowOnErrors => " with (ThrowOnErrors=true)",
            KustoScriptErrorMode.StopOnFirstError => string.Empty,
            KustoScriptErrorMode.ContinueOnErrors => " with (ContinueOnErrors=true)",
            _ => throw new InvalidOperationException($"{nameof(ErrorMode)} has the unknown value {ErrorMode}."),
        };

        return $".execute database script{properties}\n<|\n{Script}";
    }

    /// <summary>
    /// Gets no parameters: the script is the command text, not a query parameter.
    /// </summary>
    /// <returns>An empty dictionary.</returns>
    public override IDictionary<string, object> GetParameters()
        => new Dictionary<string, object>(StringComparer.Ordinal);
}
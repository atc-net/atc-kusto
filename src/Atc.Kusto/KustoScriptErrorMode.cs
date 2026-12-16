namespace Atc.Kusto;

/// <summary>
/// Specifies what a <see cref="KustoDatabaseScriptCommand"/> does when a command in the script fails.
/// </summary>
/// <remarks>
/// In every mode, the commands that ran before the failed one are not rolled back.
/// </remarks>
public enum KustoScriptErrorMode
{
    /// <summary>
    /// Stop at the failed command and throw (<c>ThrowOnErrors=true</c>).
    /// </summary>
    ThrowOnErrors,

    /// <summary>
    /// Stop at the failed command without throwing. Its row has <c>Failed</c> in
    /// <see cref="KustoDatabaseScriptCommandResult.Result"/>, so check the rows. This is the default of Kusto itself.
    /// </summary>
    StopOnFirstError,

    /// <summary>
    /// Run the rest of the script without throwing (<c>ContinueOnErrors=true</c>). The row of each failed command has
    /// <c>Failed</c> in <see cref="KustoDatabaseScriptCommandResult.Result"/>, so check the rows.
    /// </summary>
    ContinueOnErrors,
}
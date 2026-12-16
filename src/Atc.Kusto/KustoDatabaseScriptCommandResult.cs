namespace Atc.Kusto;

/// <summary>
/// The outcome of one command in a <see cref="KustoDatabaseScriptCommand"/>.
/// </summary>
/// <param name="OperationId">The identifier of the command, or an empty <see cref="Guid"/> when Kusto could not read the command.</param>
/// <param name="CommandType">The type of the command, e.g. <c>TableCreate</c>.</param>
/// <param name="CommandText">The text of the command.</param>
/// <param name="Result">The outcome: <c>Completed</c>, <c>Failed</c>, or <c>Skipped</c> for a <c>.show</c> command, which a script does not run.</param>
/// <param name="Reason">Why the command failed or was skipped; empty when it completed.</param>
public sealed record KustoDatabaseScriptCommandResult(
    Guid OperationId,
    string CommandType,
    string CommandText,
    string Result,
    string Reason);
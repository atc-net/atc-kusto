namespace Atc.Kusto.Sample.Commands;

/// <summary>
/// A command without a result, whose properties are query parameters in the .kusto file.
/// </summary>
public record AppendDailyTotalsCommand(
    DateTimeOffset FromUtc,
    DateTimeOffset ToUtc,
    IReadOnlyList<string> DeviceIds)
    : KustoCommand;
namespace Atc.Kusto.Sample.Contracts;

public record DailyTotal(
    DateTimeOffset Day,
    string DeviceId,
    double Total);
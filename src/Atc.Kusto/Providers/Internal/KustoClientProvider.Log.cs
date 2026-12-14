namespace Atc.Kusto.Providers.Internal;

public sealed partial class KustoClientProvider
{
    private const string DefaultConnectionName = "(default)";

    private readonly ILogger<KustoClientProvider> logger;

    [LoggerMessage(
        EventId = LoggingEventIdConstants.KustoClientProvider.CredentialNotUsedOverHttp,
        Level = LogLevel.Information,
        Message = "Kusto connection '{ConnectionName}' uses {DataSource} over http, so its Credential is not used.")]
    private partial void LogCredentialNotUsedOverHttp(
        string connectionName,
        string dataSource);
}
namespace Atc.Kusto.Tests.Providers.Internal;

public sealed class KustoClientProviderHttpTests
{
    private const int CredentialNotUsedOverHttpEventId = 90_000;

    [Theory]
    [InlineAutoNSubstituteData(false)]
    [InlineAutoNSubstituteData(true)]
    internal void Http_HostAddress_With_Credential_Leaves_Out_The_Credential(
        bool admin,
        IOptionsMonitor<AtcKustoOptions> monitor,
        IKustoIngestClientFactory ingestClientFactory,
        IKustoDataClientFactory dataClientFactory,
        Azure.Core.TokenCredential credential)
    {
        // Arrange
        monitor.Get(null).Returns(new AtcKustoOptions
        {
            HostAddress = new Uri("http://localhost:8080"),
            DatabaseName = "Db",
            Credential = credential,
        });
        var builders = CaptureBuilders(dataClientFactory);
        using var sut = new KustoClientProvider(monitor, ingestClientFactory, dataClientFactory, new RecordingLogger());

        // Act
        GetClient(sut, admin);

        // Assert
        builders.Should().ContainSingle();
        builders[0].DataSource.Should().Be("http://localhost:8080");
        builders[0].FederatedSecurity.Should().BeFalse();
    }

    [Theory]
    [InlineAutoNSubstituteData(false)]
    [InlineAutoNSubstituteData(true)]
    internal void Https_HostAddress_With_Credential_Uses_The_Credential(
        bool admin,
        IOptionsMonitor<AtcKustoOptions> monitor,
        IKustoIngestClientFactory ingestClientFactory,
        IKustoDataClientFactory dataClientFactory,
        Azure.Core.TokenCredential credential)
    {
        // Arrange
        monitor.Get(null).Returns(new AtcKustoOptions
        {
            HostAddress = new Uri("https://example.kusto.windows.net"),
            DatabaseName = "Db",
            Credential = credential,
        });
        var builders = CaptureBuilders(dataClientFactory);
        using var sut = new KustoClientProvider(monitor, ingestClientFactory, dataClientFactory, new RecordingLogger());

        // Act
        GetClient(sut, admin);

        // Assert
        builders.Should().ContainSingle();
        builders[0].FederatedSecurity.Should().BeTrue();
    }

    [Theory]
    [InlineAutoNSubstituteData("Data Source=http://localhost:8080;Initial Catalog=Db", false)]
    [InlineAutoNSubstituteData("Data Source=https://example.kusto.windows.net;Initial Catalog=Db", true)]
    [InlineAutoNSubstituteData("Data Source=example.kusto.windows.net;Initial Catalog=Db", true)]
    internal void ConnectionString_Uses_The_Credential_Unless_The_Data_Source_Is_Http(
        string connectionString,
        bool expectedFederatedSecurity,
        IOptionsMonitor<AtcKustoOptions> monitor,
        IKustoIngestClientFactory ingestClientFactory,
        IKustoDataClientFactory dataClientFactory,
        Azure.Core.TokenCredential credential)
    {
        // Arrange
        monitor.Get(null).Returns(new AtcKustoOptions
        {
            ConnectionString = connectionString,
            Credential = credential,
        });
        var builders = CaptureBuilders(dataClientFactory);
        using var sut = new KustoClientProvider(monitor, ingestClientFactory, dataClientFactory, new RecordingLogger());

        // Act
        sut.GetQueryClient();

        // Assert
        builders.Should().ContainSingle();
        builders[0].FederatedSecurity.Should().Be(expectedFederatedSecurity);
    }

    [Theory, AutoNSubstituteData]
    internal void Http_HostAddress_With_Credential_Logs_Once_Per_Client(
        IOptionsMonitor<AtcKustoOptions> monitor,
        IKustoIngestClientFactory ingestClientFactory,
        IKustoDataClientFactory dataClientFactory,
        Azure.Core.TokenCredential credential)
    {
        // Arrange
        monitor.Get(null).Returns(new AtcKustoOptions
        {
            HostAddress = new Uri("http://localhost:8080"),
            DatabaseName = "Db",
            Credential = credential,
        });
        CaptureBuilders(dataClientFactory);
        var logger = new RecordingLogger();
        using var sut = new KustoClientProvider(monitor, ingestClientFactory, dataClientFactory, logger);

        // Act
        sut.GetQueryClient();
        sut.GetQueryClient();

        // Assert
        logger.Entries.Should().ContainSingle();
        logger.Entries[0].Level.Should().Be(Microsoft.Extensions.Logging.LogLevel.Information);
        logger.Entries[0].EventId.Should().Be(CredentialNotUsedOverHttpEventId);
        logger.Entries[0].Message.Should().Be(
            "Kusto connection '(default)' uses http://localhost:8080 over http, so its Credential is not used.");
    }

    [Theory]
    [InlineAutoNSubstituteData("https://example.kusto.windows.net", true)]
    [InlineAutoNSubstituteData("http://localhost:8080", false)]
    internal void Does_Not_Log_When_The_Credential_Is_Used_Or_Not_Set(
        string hostAddress,
        bool withCredential,
        IOptionsMonitor<AtcKustoOptions> monitor,
        IKustoIngestClientFactory ingestClientFactory,
        IKustoDataClientFactory dataClientFactory,
        Azure.Core.TokenCredential credential)
    {
        // Arrange
        monitor.Get(null).Returns(new AtcKustoOptions
        {
            HostAddress = new Uri(hostAddress),
            DatabaseName = "Db",
            Credential = withCredential ? credential : null,
        });
        CaptureBuilders(dataClientFactory);
        var logger = new RecordingLogger();
        using var sut = new KustoClientProvider(monitor, ingestClientFactory, dataClientFactory, logger);

        // Act
        sut.GetQueryClient();
        sut.GetAdminClient();

        // Assert
        logger.Entries.Should().BeEmpty();
    }

    [Theory, AutoNSubstituteData]
    internal void GetIngestClient_With_Http_HostAddress_Logs_That_The_Credential_Is_Not_Used(
        IOptionsMonitor<AtcKustoOptions> monitor,
        IKustoIngestClientFactory ingestClientFactory,
        IKustoDataClientFactory dataClientFactory,
        Azure.Core.TokenCredential credential)
    {
        // Arrange
        monitor.Get("Emulator").Returns(new AtcKustoOptions
        {
            HostAddress = new Uri("http://localhost:8080"),
            DatabaseName = "Db",
            Credential = credential,
        });
        var logger = new RecordingLogger();
        using var sut = new KustoClientProvider(monitor, ingestClientFactory, dataClientFactory, logger);

        // Act
        ((IKustoIngestClientProvider)sut).GetIngestClient(IngestionMode.Streaming, "Emulator");

        // Assert - the credential is still passed on, for the upload containers; KustoIngestClient leaves it out for the cluster
        ingestClientFactory
            .Received(1)
            .Create(
                new Uri("http://localhost:8080"),
                credential,
                Arg.Any<IList<Uri>>(),
                IngestionMode.Streaming);
        logger.Entries.Should().ContainSingle();
        logger.Entries[0].EventId.Should().Be(CredentialNotUsedOverHttpEventId);
        logger.Entries[0].Message.Should().Be(
            "Kusto connection 'Emulator' uses http://localhost:8080 over http, so its Credential is not used.");
    }

    [Theory, AutoNSubstituteData]
    internal void GetIngestClient_With_Https_HostAddress_Passes_The_Credential(
        IOptionsMonitor<AtcKustoOptions> monitor,
        IKustoIngestClientFactory ingestClientFactory,
        IKustoDataClientFactory dataClientFactory,
        Azure.Core.TokenCredential credential)
    {
        // Arrange
        monitor.Get(null).Returns(new AtcKustoOptions
        {
            HostAddress = new Uri("https://example.kusto.windows.net"),
            DatabaseName = "Db",
            Credential = credential,
        });
        var logger = new RecordingLogger();
        using var sut = new KustoClientProvider(monitor, ingestClientFactory, dataClientFactory, logger);

        // Act
        ((IKustoIngestClientProvider)sut).GetIngestClient(IngestionMode.Streaming);

        // Assert
        ingestClientFactory
            .Received(1)
            .Create(
                new Uri("https://example.kusto.windows.net"),
                credential,
                Arg.Any<IList<Uri>>(),
                IngestionMode.Streaming);
        logger.Entries.Should().BeEmpty();
    }

    private static List<KustoConnectionStringBuilder> CaptureBuilders(
        IKustoDataClientFactory dataClientFactory)
    {
        var builders = new List<KustoConnectionStringBuilder>();
        dataClientFactory
            .CreateQueryClient(Arg.Do<KustoConnectionStringBuilder>(builders.Add))
            .Returns(_ => Substitute.For<ICslQueryProvider>());
        dataClientFactory
            .CreateAdminClient(Arg.Do<KustoConnectionStringBuilder>(builders.Add))
            .Returns(_ => Substitute.For<ICslAdminProvider>());
        return builders;
    }

    private static void GetClient(
        KustoClientProvider sut,
        bool admin)
    {
        if (admin)
        {
            sut.GetAdminClient();
        }
        else
        {
            sut.GetQueryClient();
        }
    }

    private sealed class RecordingLogger : Microsoft.Extensions.Logging.ILogger<KustoClientProvider>
    {
        public List<(Microsoft.Extensions.Logging.LogLevel Level, int EventId, string Message)> Entries { get; } = [];

        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull
            => null;

        public bool IsEnabled(Microsoft.Extensions.Logging.LogLevel logLevel)
            => true;

        public void Log<TState>(
            Microsoft.Extensions.Logging.LogLevel logLevel,
            Microsoft.Extensions.Logging.EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
            => Entries.Add((logLevel, eventId.Id, formatter(state, exception)));
    }
}
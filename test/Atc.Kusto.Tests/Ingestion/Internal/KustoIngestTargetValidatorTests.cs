namespace Atc.Kusto.Tests.Ingestion.Internal;

public sealed class KustoIngestTargetValidatorTests
{
    private static KustoIngestTarget Target(
        KustoIngestFormat format = KustoIngestFormat.MultiJson,
        string? mapping = "Mapping1",
        bool enableTracking = false)
        => new()
        {
            TableName = "T",
            Format = format,
            MappingReference = mapping,
            EnableTracking = enableTracking,
        };

    [Fact]
    public void Validate_Throws_When_Json_Without_Mapping()
    {
        var act = () => KustoIngestTargetValidator.Validate(
            Target(KustoIngestFormat.Json, mapping: null),
            IngestionMode.ManagedStreaming,
            knownPayloadByteLength: null,
            isInlineRows: false);

        act.Should().Throw<ArgumentException>().WithMessage("*MappingReference*");
    }

    [Fact]
    public void Validate_Throws_When_TableName_Is_Blank()
    {
        var target = new KustoIngestTarget { TableName = "  ", Format = KustoIngestFormat.Csv };

        var act = () => KustoIngestTargetValidator.Validate(
            target,
            IngestionMode.Queued,
            knownPayloadByteLength: null,
            isInlineRows: false);

        act.Should().Throw<ArgumentException>().WithMessage("*TableName*");
    }

    [Fact]
    public void Validate_Allows_Csv_Without_Mapping()
    {
        var act = () => KustoIngestTargetValidator.Validate(
            Target(KustoIngestFormat.Csv, mapping: null),
            IngestionMode.Queued,
            knownPayloadByteLength: null,
            isInlineRows: false);

        act.Should().NotThrow();
    }

    [Theory]
    [InlineData(KustoIngestFormat.Csv)]
    [InlineData(KustoIngestFormat.Tsv)]
    public void Validate_Throws_When_Inline_Rows_Not_Json(
        KustoIngestFormat format)
    {
        var act = () => KustoIngestTargetValidator.Validate(
            Target(format),
            IngestionMode.ManagedStreaming,
            knownPayloadByteLength: null,
            isInlineRows: true);

        act.Should().Throw<ArgumentException>().WithMessage("*inline rows*");
    }

    [Fact]
    public void Validate_Throws_When_A_Streaming_Payload_Is_Over_10_MB()
    {
        var act = () => KustoIngestTargetValidator.Validate(
            Target(),
            IngestionMode.Streaming,
            knownPayloadByteLength: KustoIngestTargetValidator.StreamingIngestionMaxBytes + 1,
            isInlineRows: true);

        act.Should().Throw<ArgumentException>().WithMessage("*10 MB*");
    }

    [Fact]
    public void Validate_Allows_A_Streaming_Payload_Of_Exactly_10_MB()
    {
        var act = () => KustoIngestTargetValidator.Validate(
            Target(),
            IngestionMode.Streaming,
            knownPayloadByteLength: KustoIngestTargetValidator.StreamingIngestionMaxBytes,
            isInlineRows: true);

        act.Should().NotThrow();
    }

    [Theory]
    [InlineData(IngestionMode.ManagedStreaming)]
    [InlineData(IngestionMode.Queued)]
    public void Validate_Allows_Oversize_Payload_For_Non_Streaming_Modes(
        IngestionMode mode)
    {
        var act = () => KustoIngestTargetValidator.Validate(
            Target(),
            mode,
            knownPayloadByteLength: KustoIngestTargetValidator.StreamingIngestionMaxBytes + 1,
            isInlineRows: true);

        act.Should().NotThrow();
    }

    [Fact]
    public void Validate_Allows_Streaming_When_Payload_Length_Unknown()
    {
        var act = () => KustoIngestTargetValidator.Validate(
            Target(),
            IngestionMode.Streaming,
            knownPayloadByteLength: null,
            isInlineRows: false);

        act.Should().NotThrow();
    }

    [Fact]
    public void Validate_Throws_When_Tracking_Is_Enabled_In_Streaming_Mode()
    {
        var act = () => KustoIngestTargetValidator.Validate(
            Target(enableTracking: true),
            IngestionMode.Streaming,
            knownPayloadByteLength: null,
            isInlineRows: false);

        act.Should().Throw<ArgumentException>().WithMessage("*EnableTracking*");
    }

    [Fact]
    public void ValidatePayloadSize_Reports_The_Callers_Parameter_Name()
    {
        var act = () => KustoIngestTargetValidator.ValidatePayloadSize(
            IngestionMode.Streaming,
            KustoIngestTargetValidator.StreamingIngestionMaxBytes + 1,
            "data");

        act.Should().Throw<ArgumentException>().Which.ParamName.Should().Be("data");
    }

    [Fact]
    public void ValidateConnection_Throws_When_Credential_Missing()
    {
        var options = new AtcKustoOptions { HostAddress = new Uri("https://example.kusto.windows.net") };

        var act = () => KustoIngestTargetValidator.ValidateConnection(options, "Sales");

        act.Should().Throw<InvalidOperationException>().WithMessage("*HostAddress and Credential*Sales*");
    }

    [Fact]
    public void ValidateConnection_Throws_For_ConnectionString_Only()
    {
        var options = new AtcKustoOptions { ConnectionString = "Data Source=https://example.kusto.windows.net" };

        var act = () => KustoIngestTargetValidator.ValidateConnection(options, connectionName: null);

        act.Should().Throw<InvalidOperationException>().WithMessage("*(default)*");
    }

    [Theory]
    [InlineData("http://localhost:8080")]
    [InlineData("HTTP://kusto:8080")]
    public void ValidateConnection_Allows_An_Http_HostAddress_Without_Credential(
        string hostAddress)
    {
        // Arrange
        var options = new AtcKustoOptions { HostAddress = new Uri(hostAddress) };

        // Act
        var act = () => KustoIngestTargetValidator.ValidateConnection(options, connectionName: null);

        // Assert
        act.Should().NotThrow();
    }

    [Fact]
    public void ValidateConnection_Throws_For_An_Http_HostAddress_With_Upload_Containers_But_No_Credential()
    {
        // Arrange
        var options = new AtcKustoOptions { HostAddress = new Uri("http://localhost:8080") };
        options.IngestUploadContainers.Add(new Uri("https://account.blob.core.windows.net/ingest"));

        // Act
        var act = () => KustoIngestTargetValidator.ValidateConnection(options, "Emulator");

        // Assert
        act.Should().Throw<InvalidOperationException>().WithMessage("*IngestUploadContainers*Credential*Emulator*");
    }

    [Theory, AutoNSubstituteData]
    public void ValidateConnection_Allows_HostAddress_And_Credential(
        Azure.Core.TokenCredential credential)
    {
        var options = new AtcKustoOptions
        {
            HostAddress = new Uri("https://example.kusto.windows.net"),
            Credential = credential,
        };

        var act = () => KustoIngestTargetValidator.ValidateConnection(options, connectionName: null);

        act.Should().NotThrow();
    }
}
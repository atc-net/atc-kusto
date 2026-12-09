namespace Atc.Kusto.CLI.Tests.Commands.Settings;

public sealed class QueryCommandSettingsTests
{
    private const string TenantId = "00000000-0000-0000-0000-000000000001";
    private const string Query = "StormEvents | take 5";

    [Fact]
    public void Validate_InlineQueryAndFile_NamesTheOption()
    {
        // Arrange
        var settings = new QueryCommandSettings
        {
            TenantId = TenantId,
            Query = Query,
            FilePath = "query.kql",
        };

        // Act
        var result = settings.Validate();

        // Assert
        result.Successful.Should().BeFalse();
        result.Message.Should().Be("Cannot specify both an inline query and --file.");
    }

    [Theory]
    [InlineData("", "--file is not set.")]
    [InlineData("does-not-exist.kql", "--file 'does-not-exist.kql' does not exist.")]
    [InlineData("does-not-exist.kql:5-10", "--file 'does-not-exist.kql' does not exist.")]
    [InlineData(":1-5", "--file path cannot be empty.")]
    [InlineData("query.kql:1-", "--file range '1-' is invalid. Use '<path>:<start>-<end>'.")]
    [InlineData("query.kql:0-1", "--file line numbers must be positive integers.")]
    [InlineData("query.kql:5-2", "--file range '5-2' is invalid. The end line must be greater than or equal to the start line.")]
    public void Validate_InvalidFile_NamesTheOption(
        string filePath,
        string expectedMessage)
    {
        // Arrange
        var settings = new QueryCommandSettings
        {
            TenantId = TenantId,
            FilePath = filePath,
        };

        // Act
        var result = settings.Validate();

        // Assert
        result.Successful.Should().BeFalse();
        result.Message.Should().Be(expectedMessage);
    }

    [Fact]
    public void Validate_UnknownFormat_NamesTheOption()
    {
        // Arrange
        var settings = new QueryCommandSettings
        {
            TenantId = TenantId,
            Query = Query,
            Format = "xml",
        };

        // Act
        var result = settings.Validate();

        // Assert
        result.Successful.Should().BeFalse();
        result.Message.Should().Be("--format must be one of: human, json, markdown, csv, tsv.");
    }

    [Theory]
    [InlineData("csv")]
    [InlineData("tsv")]
    public void Validate_ShowStatsWithDelimitedFormat_NamesBothOptions(
        string format)
    {
        // Arrange
        var settings = new QueryCommandSettings
        {
            TenantId = TenantId,
            Query = Query,
            Format = format,
            ShowStats = true,
        };

        // Act
        var result = settings.Validate();

        // Assert
        result.Successful.Should().BeFalse();
        result.Message.Should().Be($"--show-stats cannot be used with --format {format}.");
    }

    [Fact]
    public void Validate_InlineQuery_IsSuccessful()
    {
        // Arrange
        var settings = new QueryCommandSettings
        {
            TenantId = TenantId,
            Query = Query,
        };

        // Act
        var result = settings.Validate();

        // Assert
        result.Successful.Should().BeTrue();
    }
}
namespace Atc.Kusto.CLI.Tests.Commands.Settings;

public sealed class DatabaseShowCommandSettingsTests
{
    private const string TenantId = "00000000-0000-0000-0000-000000000001";

    [Fact]
    public void Validate_EmptyName_SaysWhichNameIsMissing()
    {
        // Arrange
        var settings = new DatabaseShowCommandSettings
        {
            TenantId = TenantId,
            Name = " ",
        };

        // Act
        var result = settings.Validate();

        // Assert
        result.Successful.Should().BeFalse();
        result.Message.Should().Be("Database name is required.");
    }

    [Fact]
    public void Validate_UnknownFormat_NamesTheOption()
    {
        // Arrange
        var settings = new DatabaseShowCommandSettings
        {
            TenantId = TenantId,
            Name = "Samples",
            Format = "xml",
        };

        // Act
        var result = settings.Validate();

        // Assert
        result.Successful.Should().BeFalse();
        result.Message.Should().Be("--format must be one of: human, json, markdown.");
    }

    [Theory]
    [InlineData("human")]
    [InlineData("json")]
    [InlineData("markdown")]
    [InlineData("md")]
    public void Validate_KnownFormat_IsSuccessful(string format)
    {
        // Arrange
        var settings = new DatabaseShowCommandSettings
        {
            TenantId = TenantId,
            Name = "Samples",
            Format = format,
        };

        // Act
        var result = settings.Validate();

        // Assert
        result.Successful.Should().BeTrue();
    }
}
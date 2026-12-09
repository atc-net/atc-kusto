namespace Atc.Kusto.CLI.Tests.Commands.Settings;

public sealed class DatabaseListCommandSettingsTests
{
    private const string TenantId = "00000000-0000-0000-0000-000000000001";

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Validate_TakeNotPositive_NamesTheOption(int take)
    {
        // Arrange
        var settings = new DatabaseListCommandSettings
        {
            TenantId = TenantId,
            Take = take,
        };

        // Act
        var result = settings.Validate();

        // Assert
        result.Successful.Should().BeFalse();
        result.Message.Should().Be("--take must be a positive integer.");
    }

    [Fact]
    public void Validate_UnknownFormat_NamesTheOption()
    {
        // Arrange
        var settings = new DatabaseListCommandSettings
        {
            TenantId = TenantId,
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
        var settings = new DatabaseListCommandSettings
        {
            TenantId = TenantId,
            Format = format,
        };

        // Act
        var result = settings.Validate();

        // Assert
        result.Successful.Should().BeTrue();
    }
}
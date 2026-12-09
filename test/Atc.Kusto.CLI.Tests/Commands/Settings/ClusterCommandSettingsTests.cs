namespace Atc.Kusto.CLI.Tests.Commands.Settings;

public sealed class ClusterCommandSettingsTests
{
    private const string TenantId = "00000000-0000-0000-0000-000000000001";

    [Fact]
    public void Validate_NoTenantId_NamesTheOption()
    {
        // Act
        var result = new ClusterCommandSettings().Validate();

        // Assert
        result.Successful.Should().BeFalse();
        result.Message.Should().Be("--tenant-id is not set.");
    }

    [Fact]
    public void Validate_ClusterUrlAndCluster_NamesBothOptions()
    {
        // Arrange
        var settings = new ClusterCommandSettings
        {
            TenantId = TenantId,
            ClusterUrl = new Uri("https://help.kusto.windows.net"),
            ClusterName = "help",
        };

        // Act
        var result = settings.Validate();

        // Assert
        result.Successful.Should().BeFalse();
        result.Message.Should().Be("Specify either --cluster-url or --cluster, not both.");
    }

    [Fact]
    public void Validate_ClusterUrlNotHttp_NamesTheOption()
    {
        // Arrange
        var settings = new ClusterCommandSettings
        {
            TenantId = TenantId,
            ClusterUrl = new Uri("ftp://help.kusto.windows.net"),
        };

        // Act
        var result = settings.Validate();

        // Assert
        result.Successful.Should().BeFalse();
        result.Message.Should().Be("--cluster-url must be a valid HTTP(S) URL.");
    }

    [Fact]
    public void Validate_TenantIdAndClusterUrl_IsSuccessful()
    {
        // Arrange
        var settings = new ClusterCommandSettings
        {
            TenantId = TenantId,
            ClusterUrl = new Uri("https://help.kusto.windows.net"),
        };

        // Act
        var result = settings.Validate();

        // Assert
        result.Successful.Should().BeTrue();
    }
}
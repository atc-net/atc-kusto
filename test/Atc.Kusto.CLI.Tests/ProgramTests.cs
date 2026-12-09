namespace Atc.Kusto.CLI.Tests;

/// <summary>
/// When the start-up banner and update check are written: only to a terminal, and never for output
/// a program reads (a <c>--format</c> other than <c>human</c>) or for the version.
/// </summary>
public sealed class ProgramTests
{
    [Theory]
    [InlineData]
    [InlineData("-h")]
    [InlineData("cluster", "list")]
    [InlineData("query", "StormEvents | take 5", "--tenant-id", "<GUID>")]
    [InlineData("table", "list", "--format", "human")]
    [InlineData("table", "list", "--format=human")]
    [InlineData("database", "list", "--format:human")]
    public void ShouldWriteStartupHeader_Terminal_IsTrue(params string[] args)
        => Program.ShouldWriteStartupHeader(args, isOutputRedirected: false).Should().BeTrue();

    [Theory]
    [InlineData("query", "StormEvents | take 5", "--format")]
    [InlineData("query", "StormEvents | take 5", "--FORMAT", "json")]
    [InlineData("query", "StormEvents | take 5", "--formats=json")]
    public void ShouldWriteStartupHeader_NoFormatTheParserReads_IsTrue(
        params string[] args)
        => Program.ShouldWriteStartupHeader(args, isOutputRedirected: false).Should().BeTrue();

    [Theory]
    [InlineData]
    [InlineData("cluster", "list")]
    [InlineData("query", "StormEvents | take 5", "--format", "human")]
    public void ShouldWriteStartupHeader_RedirectedOutput_IsFalse(
        params string[] args)
        => Program.ShouldWriteStartupHeader(args, isOutputRedirected: true).Should().BeFalse();

    [Theory]
    [InlineData("query", "StormEvents | take 5", "--format", "json")]
    [InlineData("query", "StormEvents | take 5", "--format=json")]
    [InlineData("query", "StormEvents | take 5", "--format:json")]
    [InlineData("query", "StormEvents | take 5", "--format", "JSON")]
    [InlineData("database", "list", "--format", "markdown")]
    [InlineData("database", "show", "MyDb", "--format=markdown")]
    [InlineData("table", "list", "--format:md")]
    [InlineData("table", "show", "StormEvents", "--format", "md")]
    [InlineData("query", "StormEvents | take 5", "--format", "csv")]
    [InlineData("query", "StormEvents | take 5", "--format=csv")]
    [InlineData("query", "StormEvents | take 5", "--format", "tsv")]
    [InlineData("query", "StormEvents | take 5", "--format:tsv")]
    [InlineData("-v")]
    [InlineData("--version")]
    public void ShouldWriteStartupHeader_MachineReadableOutputOrVersion_IsFalse(
        params string[] args)
        => Program.ShouldWriteStartupHeader(args, isOutputRedirected: false).Should().BeFalse();

    [Fact]
    public void CreateUpdateCheckOptions_UsesThePackageAndItsOptOutVariable()
    {
        var options = Program.CreateUpdateCheckOptions();

        options.PackageId.Should().Be("atc-kusto");
        options.OptOutEnvironmentVariable.Should().Be("ATC_KUSTO_NO_UPDATE_CHECK");
        options.CurrentVersion.Should().NotBeNull();
    }
}
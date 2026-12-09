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

    [Theory]
    [InlineData("--format", "json")]
    [InlineData("--format=csv")]
    [InlineData("--format:tsv")]
    [InlineData("--format", "markdown")]
    public void SetLogOutputIfNeeded_MachineReadableFormat_WritesLogLinesToStandardError(
        params string[] formatArgs)
    {
        using var standardError = new StringWriter(CultureInfo.InvariantCulture);
        var configuration = new ConsoleLoggerConfiguration();

        Program.SetLogOutputIfNeeded(["query", "StormEvents | take 5", .. formatArgs], configuration, standardError);

        using (var provider = new ConsoleLoggerProvider(configuration))
        {
            provider.CreateLogger("Test").Log(LogLevel.Information, default, "Executing query", exception: null, (state, _) => state);
        }

        standardError.ToString().Should().Contain("Executing query");
    }

    [Theory]
    [InlineData]
    [InlineData("--format", "human")]
    public void SetLogOutputIfNeeded_HumanFormat_KeepsTheLogLinesOnStandardOutput(
        params string[] formatArgs)
    {
        using var standardError = new StringWriter(CultureInfo.InvariantCulture);
        var configuration = new ConsoleLoggerConfiguration();

        Program.SetLogOutputIfNeeded(["query", "StormEvents | take 5", .. formatArgs], configuration, standardError);

        configuration.ConsoleSettings.Should().BeNull();
    }

    [Theory]
    [InlineData("query", "-", "--tenant-id", "<GUID>")]
    [InlineData("query", "--tenant-id", "<GUID>", "-")]
    [InlineData("query", "--tenant-id", "<GUID>", "--format", "csv", "-")]
    public void RemoveStandardInputArgument_QueryWithDash_RemovesTheDash(
        params string[] args)
        => Program.RemoveStandardInputArgument(args).Should().Equal(args.Where(arg => arg != "-"));

    [Theory]
    [InlineData]
    [InlineData("query", "StormEvents | take 5", "--tenant-id", "<GUID>")]
    [InlineData("query", "--file", "query.kql", "--tenant-id", "<GUID>")]
    [InlineData("table", "list", "-")]
    public void RemoveStandardInputArgument_NoDashForQuery_KeepsTheArguments(
        params string[] args)
        => Program.RemoveStandardInputArgument(args).Should().Equal(args);

    [Theory]
    [InlineData("Unknown option 'bogus'", "cluster", "list", "--bogus")]
    [InlineData("Unknown option 'fromat'", "query", "StormEvents | take 5", "--tenant-id", "<GUID>", "--fromat", "json")]
    [InlineData("--tenant-id is not set.", "query", "StormEvents | take 5")]
    [InlineData("--format must be one of", "table", "list", "--tenant-id", "<GUID>", "--format", "xml")]
    [InlineData("missing required argument", "table", "show", "--tenant-id", "<GUID>")]
    public async Task RunAsync_InvalidArguments_ExitsWithFailure(
        string expectedOutput,
        params string[] args)
    {
        using var writer = new StringWriter(CultureInfo.InvariantCulture);
        var app = CreateCommandApp(writer);

        var exitCode = await Program.RunAsync(app, args, TestContext.Current.CancellationToken);

        exitCode.Should().Be(ConsoleExitStatusCodes.Failure);
        writer.ToString().Should().Contain(expectedOutput);
    }

    [Fact]
    public async Task RunAsync_Version_ExitsWithSuccess()
    {
        using var writer = new StringWriter(CultureInfo.InvariantCulture);
        var app = CreateCommandApp(writer);

        var exitCode = await Program.RunAsync(app, ["--version"], TestContext.Current.CancellationToken);

        exitCode.Should().Be(ConsoleExitStatusCodes.Success);
    }

    [Fact]
    public void CreateUpdateCheckOptions_UsesThePackageAndItsOptOutVariable()
    {
        var options = Program.CreateUpdateCheckOptions();

        options.PackageId.Should().Be("atc-kusto");
        options.OptOutEnvironmentVariable.Should().Be("ATC_KUSTO_NO_UPDATE_CHECK");
        options.CurrentVersion.Should().NotBeNull();
    }

    private static CommandApp CreateCommandApp(StringWriter writer)
    {
        var services = new ServiceCollection();
        services.AddSingleton<ILoggerFactory>(NullLoggerFactory.Instance);
        services.AddSingleton(Substitute.For<ICliConfigStore>());
        services.AddSingleton(Substitute.For<ICliKustoClientFactory>());
        services.AddSingleton(Substitute.For<IKustoQueryExecutor>());
        services.AddSingleton(Substitute.For<IKustoSchemaExporter>());

        var console = AnsiConsole.Create(new AnsiConsoleSettings { Out = new AnsiConsoleOutput(writer) });
        var app = new CommandApp(new TypeRegistrar(services));
        app.ConfigureCommands();
        app.Configure(config => config.ConfigureConsole(console));

        return app;
    }
}
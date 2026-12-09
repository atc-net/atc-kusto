namespace Atc.Kusto.CLI.Tests.Extensions;

public sealed class CommandAppExtensionsTests
{
    [Theory]
    [InlineData("-v")]
    [InlineData("--version")]
    public async Task ConfigureCommands_Version_WritesOnlyTheVersionAndExitsWithZero(
        string argument)
    {
        using var writer = new StringWriter(CultureInfo.InvariantCulture);
        var console = AnsiConsole.Create(new AnsiConsoleSettings { Out = new AnsiConsoleOutput(writer) });
        var app = new CommandApp();
        app.ConfigureCommands();
        app.Configure(config => config.ConfigureConsole(console));

        var exitCode = await app.RunAsync([argument], TestContext.Current.CancellationToken);

        exitCode.Should().Be(0);
        writer.ToString().Trim().Should().Be(Program.GetDisplayVersion());
    }

    [Theory]
    [InlineData("cluster", "list", "--bogus")]
    [InlineData("query", "StormEvents | take 5", "--tenant-id", "<GUID>", "--fromat", "json")]
    [InlineData("table", "list", "--tenant-id", "<GUID>", "--FORMAT", "json")]
    public async Task ConfigureCommands_UnknownOption_IsRefused(
        params string[] args)
    {
        using var writer = new StringWriter(CultureInfo.InvariantCulture);
        var console = AnsiConsole.Create(new AnsiConsoleSettings { Out = new AnsiConsoleOutput(writer) });
        var app = new CommandApp();
        app.ConfigureCommands();
        app.Configure(config => config.ConfigureConsole(console));

        var exitCode = await app.RunAsync(args, TestContext.Current.CancellationToken);

        exitCode.Should().NotBe(0);
        writer.ToString().Should().Contain("Unknown option");
    }

    [Fact]
    public async Task ConfigureCommands_ClusterList_AcceptsVerbose()
    {
        using var writer = new StringWriter(CultureInfo.InvariantCulture);
        var console = AnsiConsole.Create(new AnsiConsoleSettings { Out = new AnsiConsoleOutput(writer) });
        var configStore = Substitute.For<ICliConfigStore>();

        // The command stops when it loads the config, before it writes to the shared console.
        configStore
            .LoadAsync(Arg.Any<CancellationToken>())
            .Returns(Task.FromException<KustoCliConfig>(new InvalidOperationException("Config loaded")));
        var app = new CommandApp();
        app.ConfigureCommands();
        app.Configure(config =>
        {
            config.ConfigureConsole(console);
            config.PropagateExceptions();
            config.Settings.Registrar.RegisterInstance(configStore);
        });

        var act = () => app.RunAsync(["cluster", "list", "--verbose"], TestContext.Current.CancellationToken);

        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("Config loaded");
    }

    [Fact]
    public async Task ConfigureCommands_Examples_AreValid()
    {
        using var writer = new StringWriter(CultureInfo.InvariantCulture);
        var console = AnsiConsole.Create(new AnsiConsoleSettings { Out = new AnsiConsoleOutput(writer) });
        var app = new CommandApp();
        app.ConfigureCommands();
        app.Configure(config =>
        {
            config.ConfigureConsole(console);
            config.ValidateExamples();
            config.PropagateExceptions();
        });

        var exitCode = await app.RunAsync(["--help"], TestContext.Current.CancellationToken);

        exitCode.Should().Be(0);
    }

    [Fact]
    public void GetDisplayVersion_HasNoSourceRevision()
        => Program.GetDisplayVersion().Should().NotBeNullOrWhiteSpace().And.NotContain("+");
}
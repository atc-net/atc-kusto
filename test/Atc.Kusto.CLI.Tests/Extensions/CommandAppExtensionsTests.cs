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

    [Fact]
    public void GetDisplayVersion_HasNoSourceRevision()
        => Program.GetDisplayVersion().Should().NotBeNullOrWhiteSpace().And.NotContain("+");
}
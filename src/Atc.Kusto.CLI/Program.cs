namespace Atc.Kusto.CLI;

public static class Program
{
    /// <summary>
    /// The NuGet package id of the tool, which the update check looks up.
    /// </summary>
    public const string PackageId = "atc-kusto";

    /// <summary>
    /// The environment variable that turns the start-up update check off (<c>1</c> or <c>true</c>).
    /// </summary>
    public const string NoUpdateCheckVariable = "ATC_KUSTO_NO_UPDATE_CHECK";

    private const string FormatOption = "--format";
    private const string QueryCommandName = "query";
    private const string StandardInputArgument = "-";

    public static async Task<int> Main(string[] args)
    {
        ArgumentNullException.ThrowIfNull(args);

        var startupArgs = args;
        args = SetHelpArgumentIfNeeded(args);

        var configuration = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: false, reloadOnChange: false)
            .Build();

        var consoleLoggerConfiguration = new ConsoleLoggerConfiguration();
        configuration.GetSection("ConsoleLogger").Bind(consoleLoggerConfiguration);

        ProgramCsHelper.SetMinimumLogLevelIfNeeded(args, consoleLoggerConfiguration);
        SetLogOutputIfNeeded(args, consoleLoggerConfiguration, System.Console.Error);

        if (ShouldWriteStartupHeader(startupArgs, System.Console.IsOutputRedirected))
        {
            await WriteStartupHeaderAsync(startupArgs);
        }

        var serviceCollection = ServiceCollectionFactory.Create(consoleLoggerConfiguration);
        serviceCollection.AddSingleton<ICliKustoClientFactory, CliKustoClientFactory>();
        serviceCollection.AddSingleton<ICliConfigStore, FileCliConfigStore>();
        serviceCollection.AddTransient<IKustoSchemaExporter, KustoSchemaExporter>();
        serviceCollection.AddTransient<IKustoQueryExecutor, KustoQueryExecutor>();

        var app = CommandAppFactory.Create(serviceCollection);
        app.ConfigureCommands();

        return await RunAsync(app, args);
    }

    /// <summary>
    /// Runs the command line and returns the exit code: <see cref="ConsoleExitStatusCodes.Success"/> (0), or
    /// <see cref="ConsoleExitStatusCodes.Failure"/> (1) for a failed command and for the negative codes the
    /// command-line parser returns for an invalid argument, a failed validation or an unexpected exception.
    /// </summary>
    /// <param name="app">The command application.</param>
    /// <param name="args">The command-line arguments.</param>
    /// <param name="cancellationToken">A token that cancels the command.</param>
    /// <returns>The exit code.</returns>
    public static async Task<int> RunAsync(
        ICommandApp app,
        string[] args,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(app);
        ArgumentNullException.ThrowIfNull(args);

        var exitCode = await app.RunAsync(RemoveStandardInputArgument(args), cancellationToken);

        return exitCode < 0
            ? ConsoleExitStatusCodes.Failure
            : exitCode;
    }

    /// <summary>
    /// Tells whether the banner and the update check are written before the command runs. They are written
    /// only to a terminal: not when the output is redirected (a pipe, a file, a CI log, a coding agent), not for
    /// a <c>--format</c> other than <c>human</c> (<c>json</c>, <c>markdown</c>, <c>md</c>, <c>csv</c> or <c>tsv</c>),
    /// whose output is read by a program, and not for <c>-v</c> or <c>--version</c>.
    /// </summary>
    /// <param name="args">The command-line arguments.</param>
    /// <param name="isOutputRedirected">Whether the standard output is redirected.</param>
    /// <returns><see langword="true"/> when the banner and the update check are written; otherwise <see langword="false"/>.</returns>
    public static bool ShouldWriteStartupHeader(
        string[] args,
        bool isOutputRedirected)
    {
        ArgumentNullException.ThrowIfNull(args);

        return !isOutputRedirected &&
               !HasMachineReadableFormat(args) &&
               !args.Any(arg =>
                   arg.Equals(CommandConstants.ArgumentShortVersion, StringComparison.Ordinal) ||
                   arg.Equals(CommandConstants.ArgumentLongVersion, StringComparison.Ordinal));
    }

    /// <summary>
    /// The options of the start-up update check: the tool's package, its own opt-out variable and the version
    /// of the running tool.
    /// </summary>
    /// <returns>The options.</returns>
    public static CliUpdateCheckOptions CreateUpdateCheckOptions()
        => new(PackageId)
        {
            CurrentVersion = CliHelper.GetCurrentVersion(),
            OptOutEnvironmentVariable = NoUpdateCheckVariable,
        };

    /// <summary>
    /// The version of the running tool, as the banner and <c>--version</c> show it: the informational version
    /// without its <c>+</c> metadata (the source revision), for example <c>4.0.0</c>.
    /// </summary>
    /// <returns>The version.</returns>
    public static string GetDisplayVersion()
        => typeof(Program).Assembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()
            ?.InformationalVersion.Split('+')[0] ?? "dev";

    /// <summary>
    /// Sends the log lines to standard error when <c>--format</c> is not <c>human</c> (<c>json</c>, <c>markdown</c>,
    /// <c>md</c>, <c>csv</c> or <c>tsv</c>), so standard output holds only the result that a program reads.
    /// </summary>
    /// <param name="args">The command-line arguments.</param>
    /// <param name="consoleLoggerConfiguration">The configuration of the console logger.</param>
    /// <param name="standardError">The writer for standard error, normally <see cref="System.Console.Error"/>.</param>
    public static void SetLogOutputIfNeeded(
        string[] args,
        ConsoleLoggerConfiguration consoleLoggerConfiguration,
        TextWriter standardError)
    {
        ArgumentNullException.ThrowIfNull(args);
        ArgumentNullException.ThrowIfNull(consoleLoggerConfiguration);
        ArgumentNullException.ThrowIfNull(standardError);

        if (!HasMachineReadableFormat(args))
        {
            return;
        }

        consoleLoggerConfiguration.ConsoleSettings = new AnsiConsoleSettings
        {
            Ansi = AnsiSupport.Detect,
            ColorSystem = ColorSystemSupport.Detect,
            Out = new AnsiConsoleOutput(standardError),
        };
    }

    /// <summary>
    /// Removes a lone <c>-</c> from the arguments of the <c>query</c> command. <c>query -</c> reads the query from
    /// standard input, which is what <c>query</c> does when no query is given and the input is redirected; the
    /// command-line parser would otherwise refuse <c>-</c> as an option without a name.
    /// </summary>
    /// <param name="args">The command-line arguments.</param>
    /// <returns>The arguments without a lone <c>-</c> when the command is <c>query</c>; otherwise the arguments.</returns>
    public static string[] RemoveStandardInputArgument(string[] args)
    {
        ArgumentNullException.ThrowIfNull(args);

        var isQueryWithStandardInput = args.Length > 0 &&
                                       args[0].Equals(QueryCommandName, StringComparison.Ordinal) &&
                                       args.Contains(StandardInputArgument, StringComparer.Ordinal);

        return isQueryWithStandardInput
            ? [.. args.Where(arg => !arg.Equals(StandardInputArgument, StringComparison.Ordinal))]
            : args;
    }

    private static Task WriteStartupHeaderAsync(string[] args)
    {
        System.Console.OutputEncoding = Encoding.UTF8;

        StartupBanner.Print(GetDisplayVersion());

        // Best effort: nuget.org is asked within 2 seconds, and nothing is written when it does not answer,
        // for a development build, in CI (CI=true) or when ATC_KUSTO_NO_UPDATE_CHECK is set.
        return CliUpdateCheckHelper.CheckForUpdatesAsync(args, CreateUpdateCheckOptions());
    }

    private static bool HasMachineReadableFormat(string[] args)
    {
        for (var i = 0; i < args.Length; i++)
        {
            var format = GetOptionValue(args, i, FormatOption);
            if (format is not null &&
                OutputFormatParser.Parse(format) is not OutputFormat.Human)
            {
                return true;
            }
        }

        return false;
    }

    private static string? GetOptionValue(
        string[] args,
        int index,
        string optionName)
    {
        var arg = args[index];
        if (arg.Equals(optionName, StringComparison.Ordinal))
        {
            return index + 1 < args.Length
                ? args[index + 1]
                : null;
        }

        var hasInlineValue = arg.Length > optionName.Length &&
                             arg.StartsWith(optionName, StringComparison.Ordinal) &&
                             arg[optionName.Length] is '=' or ':';

        return hasInlineValue
            ? arg[(optionName.Length + 1)..]
            : null;
    }

    private static string[] SetHelpArgumentIfNeeded(string[] args)
        => args.Length == 0
            ? [CommandConstants.ArgumentShortHelp]
            : args;
}
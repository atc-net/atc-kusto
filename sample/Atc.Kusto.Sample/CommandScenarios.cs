namespace Atc.Kusto.Sample;

/// <summary>
/// One method per way to run a management command. They create, fill and drop tables whose names start
/// with "Sample", so they need a database you can write to, such as the Kusto emulator.
/// </summary>
public sealed class CommandScenarios
{
    /// <summary>
    /// The second command fails, because the table doesn't exist.
    /// </summary>
    private const string FailingScript = """
        .create-merge table SampleBeforeError (Id:long)

        .alter-merge table SampleMissing policy retention softdelete = 1d

        .create-merge table SampleAfterError (Id:long)
        """;

    private static readonly string[] TableNames =
    [
        "SampleReadings",
        "SampleDailyTotals",
        "SampleBeforeError",
        "SampleAfterError",
    ];

    private readonly IKustoProcessor processor;
    private readonly ILogger<CommandScenarios> logger;

    public CommandScenarios(
        IKustoProcessor processor,
        ILogger<CommandScenarios> logger)
    {
        this.processor = processor;
        this.logger = logger;
    }

    public async Task RunAllAsync(CancellationToken cancellationToken)
    {
        await SetUpWithAScriptAsync(cancellationToken);
        await CommandWithRowsAsync(cancellationToken);
        await CommandWithASingleValueAsync(cancellationToken);
        await CommandWithParametersAndOptionsAsync(cancellationToken);
        await InvalidTimeoutAsync(cancellationToken);
        await ScriptThatThrowsAsync(cancellationToken);
        await ScriptThatStopsAsync(cancellationToken);
        await ScriptThatContinuesAsync(cancellationToken);
        await CommandTextFromCodeAsync(cancellationToken);
    }

    /// <summary>
    /// Several commands in one call. The result has a row for each command that ran.
    /// </summary>
    private async Task SetUpWithAScriptAsync(
        CancellationToken cancellationToken)
    {
        logger.LogInformation("--- 1. A script with several commands (KustoDatabaseScriptCommand)");

        const string script = """
            .create-merge table SampleReadings (Timestamp:datetime, DeviceId:string, Value:real)

            .create-merge table SampleDailyTotals (Day:datetime, DeviceId:string, Total:real)

            .set-or-replace SampleReadings <|
                datatable (Timestamp:datetime, DeviceId:string, Value:real)
                [
                    datetime(2026-01-01 08:00), "device-1", 10.5,
                    datetime(2026-01-01 16:00), "device-1", 4.5,
                    datetime(2026-01-01 12:00), "device-2", 7.0,
                    datetime(2026-01-02 12:00), "device-1", 3.0,
                    datetime(2026-01-02 12:00), "device-3", 99.0,
                ]
            """;

        var results = await processor.ExecuteCommand(
            new KustoDatabaseScriptCommand(script),
            cancellationToken);

        LogResults(results);
    }

    /// <summary>
    /// KustoCommand&lt;T&gt;: the rows come back as an array.
    /// </summary>
    private async Task CommandWithRowsAsync(CancellationToken cancellationToken)
    {
        logger.LogInformation("--- 2. A command that returns rows (KustoCommand<T>)");

        var tables = await processor.ExecuteCommand(
            new ShowTablesCommand(),
            cancellationToken);

        foreach (var table in tables ?? [])
        {
            logger.LogInformation("\t{TableName}", table.TableName);
        }
    }

    /// <summary>
    /// IKustoCommand&lt;T&gt;: the command reads the result itself.
    /// </summary>
    private async Task CommandWithASingleValueAsync(
        CancellationToken cancellationToken)
    {
        logger.LogInformation("--- 3. A command that reads its own result (IKustoCommand<T>)");

        var count = await processor.ExecuteCommand(
            new CountTablesCommand(),
            cancellationToken);

        logger.LogInformation("\t{Count} tables", count);
    }

    /// <summary>
    /// KustoCommand: no result. The properties are query parameters, and the options apply to this call only.
    /// </summary>
    private async Task CommandWithParametersAndOptionsAsync(
        CancellationToken cancellationToken)
    {
        logger.LogInformation("--- 4. A command with query parameters and options (KustoCommand)");

        var command = new AppendDailyTotalsCommand(
            FromUtc: new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero),
            ToUtc: new DateTimeOffset(2026, 1, 3, 0, 0, 0, TimeSpan.Zero),
            DeviceIds: ["device-1", "device-2"]);

        var options = new AtcCommandOptions
        {
            CommandTimeout = TimeSpan.FromMinutes(30),
            LogQueryParameters = true,

            // Only used when the cluster rejects the command because it is too busy.
            ThrottledRetryDelays = [TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(15)],
        };

        await processor.ExecuteCommand(command, options, cancellationToken);

        var totals = await processor.ExecuteQuery(new DailyTotalsQuery(), cancellationToken);

        foreach (var total in totals ?? [])
        {
            logger.LogInformation("\t{Day:yyyy-MM-dd} {DeviceId}: {Total}", total.Day, total.DeviceId, total.Total);
        }
    }

    /// <summary>
    /// Kusto allows at most 1 hour, so this throws before anything is sent.
    /// </summary>
    private async Task InvalidTimeoutAsync(CancellationToken cancellationToken)
    {
        logger.LogInformation("--- 5. A timeout that is too long");

        try
        {
            await processor.ExecuteCommand(
                new ShowTablesCommand(),
                new AtcCommandOptions { CommandTimeout = TimeSpan.FromHours(2) },
                cancellationToken);
        }
        catch (ArgumentOutOfRangeException ex)
        {
            logger.LogInformation(ex, "\tThrew as expected, before anything was sent.");
        }
    }

    /// <summary>
    /// The default error mode: the script stops at the failed command, and ExecuteCommand throws.
    /// </summary>
    private async Task ScriptThatThrowsAsync(
        CancellationToken cancellationToken)
    {
        logger.LogInformation("--- 6. A failing script with ThrowOnErrors (default)");

        try
        {
            await processor.ExecuteCommand(
                new KustoDatabaseScriptCommand(FailingScript),
                cancellationToken);
        }
        catch (KustoException ex)
        {
            logger.LogInformation(ex, "\tThrew as expected.");
        }
    }

    /// <summary>
    /// The script stops at the failed command. Nothing is thrown, so check the rows.
    /// </summary>
    private async Task ScriptThatStopsAsync(CancellationToken cancellationToken)
    {
        logger.LogInformation("--- 7. A failing script with StopOnFirstError");

        var results = await processor.ExecuteCommand(
            new KustoDatabaseScriptCommand(FailingScript, KustoScriptErrorMode.StopOnFirstError),
            cancellationToken);

        LogResults(results);
    }

    /// <summary>
    /// The script runs the commands after the failed one too. Nothing is thrown, so check the rows.
    /// </summary>
    private async Task ScriptThatContinuesAsync(
        CancellationToken cancellationToken)
    {
        logger.LogInformation("--- 8. A failing script with ContinueOnErrors");

        var results = await processor.ExecuteCommand(
            new KustoDatabaseScriptCommand(FailingScript, KustoScriptErrorMode.ContinueOnErrors),
            cancellationToken);

        LogResults(results);
    }

    /// <summary>
    /// The command text is built in code. This also removes the tables of this sample.
    /// </summary>
    private async Task CommandTextFromCodeAsync(
        CancellationToken cancellationToken)
    {
        logger.LogInformation("--- 9. A command that builds its text in code (GetQueryText)");

        foreach (var tableName in TableNames)
        {
            await processor.ExecuteCommand(
                new DropTableCommand(tableName),
                cancellationToken);

            logger.LogInformation("\tDropped {TableName}", tableName);
        }
    }

    private void LogResults(KustoDatabaseScriptCommandResult[]? results)
    {
        foreach (var result in results ?? [])
        {
            logger.LogInformation(
                "\t{Result}: {CommandType} {Reason}",
                result.Result,
                result.CommandType,
                result.Reason);
        }
    }
}
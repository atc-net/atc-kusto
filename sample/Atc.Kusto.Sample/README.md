# Atc.Kusto.Sample

A console app that uses the library directly, without an API. It has two parts:

| Part | Runs against | Run it with |
| --- | --- | --- |
| **Queries** (default): queries, several result sets, streaming, cancellation and a command that lists the tables | Microsoft's public, read-only cluster `help.kusto.windows.net`. Sign in first, for example with `az login`. | `dotnet run` |
| **Commands**: every way to run a management command | The Kusto emulator, because the commands create, fill and drop tables | `dotnet run -- commands` |

In Visual Studio and Rider, choose the launch profile **Commands (Kusto emulator)** to debug the second part.

## Commands

Start the [Kusto emulator](https://learn.microsoft.com/azure/data-explorer/kusto-emulator-overview) and wait until it answers, which can take a minute:

```bash
docker run -d --name kusto-emulator -e ACCEPT_EULA=Y -m 4G -p 8080:8080 mcr.microsoft.com/azuredataexplorer/kustainer-linux:latest
```

Then run `dotnet run -- commands`. Add the address when the emulator is on another port: `dotnet run -- commands http://localhost:8092`. The database is `NetDefaultDB`.

The scenarios are in [`CommandScenarios.cs`](CommandScenarios.cs), one method each:

| # | Scenario | Type |
| - | -------- | ---- |
| 1 | Create and fill the tables with a script | `KustoDatabaseScriptCommand` |
| 2 | List the tables | `KustoCommand<T>` |
| 3 | Count the tables, returned as one number | `IKustoCommand<T>` with its own `ReadResult` |
| 4 | Append daily totals, with query parameters, a timeout, logging of the parameters and retries when throttled | `KustoCommand` with `AtcCommandOptions` |
| 5 | A timeout above 1 hour, which throws before the command is sent | `AtcCommandOptions.CommandTimeout` |
| 6 | A script that fails and throws | `KustoScriptErrorMode.ThrowOnErrors` (default) |
| 7 | A script that fails and stops | `KustoScriptErrorMode.StopOnFirstError` |
| 8 | A script that fails and continues | `KustoScriptErrorMode.ContinueOnErrors` |
| 9 | Drop the tables, with a command text that is built in code | `KustoCommand` with `GetQueryText()` overridden |

The last scenario removes the tables again, so you can run the sample as often as you like. Remove the emulator with `docker rm -f kusto-emulator`.
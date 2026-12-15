namespace Atc.Kusto.Tests;

/// <summary>
/// The errors that the Kusto SDK throws for a throttled command, with the error body of a real cluster (shortened).
/// </summary>
internal static class ThrottlingErrors
{
    /// <summary>
    /// The cluster rejected the command before it ran.
    /// </summary>
    public static KustoRequestThrottledException CommandRejected()
        => Create(
            "Kusto.DataNode.Exceptions.ControlCommandThrottledException",
            "The control command was aborted due to throttling. Retrying after some backoff might succeed. CommandType: 'TableSetOrAppend', Capacity: 1, Origin: 'CapacityPolicy/Ingestion'.");

    /// <summary>
    /// A script stopped at a throttled command, after the commands before it had run.
    /// </summary>
    public static KustoRequestThrottledException ScriptAborted()
        => Create(
            "Kusto.Common.Svc.Exceptions.AdminCommandExecuteScriptAbortedException",
            "The command script was aborted due to a failure in command number 2 (1-based). Command: '.set-or-append Quick <| print x = 2'. Details: 'The control command was aborted due to throttling.'");

    /// <summary>
    /// A throttling error with the given error body.
    /// </summary>
    /// <param name="errorBody">The error body, which is JSON from a real cluster.</param>
    public static KustoRequestThrottledException WithBody(string errorBody)
        => new(
            "429-TooManyRequests",
            "TooManyRequests",
            errorBody,
            "https://example.kusto.windows.net/v1/rest/mgmt",
            "TestDatabase",
            "KD2RunCommand;1",
            Guid.Empty,
            429,
            "Too many requests",
            false);

    private static KustoRequestThrottledException Create(
        string type,
        string message)
        => WithBody(
            JsonSerializer.Serialize(
                new Dictionary<string, object>(StringComparer.Ordinal)
                {
                    ["error"] = new Dictionary<string, object>(StringComparer.Ordinal)
                    {
                        ["code"] = "Too many requests",
                        ["message"] = "Request is denied due to throttling.",
                        ["@type"] = type,
                        ["@message"] = message,
                        ["@failureCode"] = 429,
                        ["@permanent"] = false,
                    },
                }));
}
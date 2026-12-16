namespace Atc.Kusto.Options;

/// <summary>
/// Options for a management command run with <see cref="IKustoProcessor.ExecuteCommand(IKustoCommand, AtcCommandOptions?, CancellationToken)"/>.
/// </summary>
public class AtcCommandOptions
{
    /// <summary>
    /// Gets or sets how long the cluster runs the command before it times out (the <c>servertimeout</c> request property).
    /// Default is <see langword="null"/>, which uses the Kusto default for management commands of 10 minutes.
    /// </summary>
    /// <remarks>
    /// Must be more than zero and at most 1 hour, the longest timeout Kusto allows. Any other value throws
    /// <see cref="ArgumentOutOfRangeException"/> before the command is sent.
    /// </remarks>
    public TimeSpan? CommandTimeout { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the cluster logs the values of the command's query parameters
    /// (the <c>query_log_query_parameters</c> request property). <c>.show commands</c> and <c>.show commands-and-queries</c>
    /// then show them under <c>Parameters</c> in the <c>ClientRequestProperties</c> column; without it they show <c>*****</c>.
    /// Default is <see langword="false"/>.
    /// </summary>
    /// <remarks>
    /// The values are stored on the cluster, so leave this off for commands whose parameters hold sensitive data.
    /// </remarks>
    public bool LogQueryParameters { get; set; }

    /// <summary>
    /// Gets or sets how long to wait before each retry when the cluster throttles the command.
    /// The number of waits is the number of retries.
    /// Default is <see langword="null"/>, which, like an empty list, sends the command once.
    /// </summary>
    /// <remarks>
    /// A command is only retried when the cluster rejected it before running it (<see cref="KustoRequestThrottledException"/>).
    /// After any other failure the command may have run, so it is not sent again. That includes a timeout, and a script
    /// (<c>.execute database script</c>) that stops at a throttled command after the commands before it have run.
    /// <see cref="CommandTimeout"/> applies to each try, and the waits come on top of it.
    /// </remarks>
    public IReadOnlyList<TimeSpan>? ThrottledRetryDelays { get; set; }
}
namespace Atc.Kusto.Options;

/// <summary>
/// Options for a management command run with <see cref="IKustoProcessor.ExecuteCommand(IKustoCommand, AtcCommandOptions?, CancellationToken)"/>.
/// </summary>
public class AtcCommandOptions
{
    /// <summary>
    /// Gets or sets how long the cluster runs the command before it times out (the <c>servertimeout</c> request property).
    /// Default is <see langword="null"/>, which uses the Kusto default for management commands of 10 minutes. At most 1 hour.
    /// </summary>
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
}
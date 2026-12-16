namespace Atc.Kusto.Options;

public abstract class AtcQueryOptionsBase
{
    /// <summary>
    /// Gets or sets the server-side query timeout.
    /// Default is null (uses Kusto server default of ~4 minutes).
    /// </summary>
    /// <remarks>
    /// Must be more than zero and at most 1 hour, the longest timeout Kusto allows. Any other value throws
    /// <see cref="ArgumentOutOfRangeException"/> before the query is sent.
    /// </remarks>
    public TimeSpan? QueryTimeout { get; set; }

    /// <summary>
    /// Limits query results to a specified number of records.
    /// </summary>
    public long? QueryTakeMaxRecords { get; set; }

    /// <summary>
    /// Enables suppressing truncation of the query results returned to the caller.
    /// When enabled, the query results are not limited to 500000 rows or 64MB in size.
    /// </summary>
    /// <remarks>
    /// If either <see cref="QueryTakeMaxRecords"/>, <see cref="TruncationMaxRecords"/> or <see cref="TruncationMaxSize"/> is set <see cref="NoTruncation"/> will be ignored.
    /// </remarks>
    public bool NoTruncation { get; set; }

    /// <summary>
    /// Overrides the default maximum number of records a query is allowed to return to the caller(truncation).
    /// </summary>
    public long? TruncationMaxRecords { get; set; }

    /// <summary>
    /// Overrides the default maximum data size a query is allowed to return to the caller(truncation).
    /// </summary>
    public long? TruncationMaxSize { get; set; }

    /// <summary>
    /// Enables issuing a server-side cancel command when the provided CancellationToken is triggered.
    /// </summary>
    public bool EnableServerSideCancellation { get; set; } = true;
}
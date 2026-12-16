namespace Atc.Kusto;

/// <summary>
/// Provides functionality to process and execute Kusto commands and queries.
/// </summary>
/// <remarks>
/// When the <c>cancellationToken</c> is cancelled, every method ends with an
/// <see cref="OperationCanceledException"/>, never with <see langword="null"/>: the Kusto SDK's own
/// cancellation errors are translated, with the original as <see cref="Exception.InnerException"/>.
/// Those errors are only translated when the token was cancelled; one raised for another reason (e.g. a
/// <c>.cancel query</c> run by someone else) is handled as an ordinary failure.
/// </remarks>
public interface IKustoProcessor
{
    /// <summary>
    /// Executes a Kusto command asynchronously using a script handler created by the factory.
    /// </summary>
    /// <remarks>
    /// The Kusto SDK cannot cancel a control command, so <paramref name="cancellationToken"/> is checked
    /// before the command is sent; a command that has started runs to completion. The outcome you see
    /// therefore always matches what happened on the cluster.
    /// </remarks>
    /// <param name="command">The Kusto command to be executed.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    /// <exception cref="OperationCanceledException">
    /// Thrown when <paramref name="cancellationToken"/> is cancelled before the command is sent, or the
    /// command fails while it is cancelled.
    /// </exception>
    Task ExecuteCommand(
        IKustoCommand command,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Executes a Kusto command asynchronously using a script handler created by the factory, with the given options.
    /// </summary>
    /// <remarks>
    /// The Kusto SDK cannot cancel a control command, so <paramref name="cancellationToken"/> is checked
    /// before the command is sent; a command that has started runs to completion. The outcome you see
    /// therefore always matches what happened on the cluster. A command is only sent again when the cluster
    /// throttled it and <see cref="AtcCommandOptions.ThrottledRetryDelays"/> has waits.
    /// </remarks>
    /// <param name="command">The Kusto command to be executed.</param>
    /// <param name="options">The command options, or <see langword="null"/> to use the defaults.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    /// <exception cref="OperationCanceledException">
    /// Thrown when <paramref name="cancellationToken"/> is cancelled before the command is sent or while
    /// it waits to be retried, or the command fails while it is cancelled.
    /// </exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <see cref="AtcCommandOptions.CommandTimeout"/> is not more than zero and at most 1 hour,
    /// or <see cref="AtcCommandOptions.ThrottledRetryDelays"/> has a negative wait.
    /// </exception>
    Task ExecuteCommand(
        IKustoCommand command,
        AtcCommandOptions? options,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Executes a Kusto command asynchronously and returns its result of type <typeparamref name="T"/>.
    /// </summary>
    /// <remarks>
    /// The Kusto SDK cannot cancel a control command, so <paramref name="cancellationToken"/> is checked
    /// before the command is sent; a command that has started runs to completion. The outcome you see
    /// therefore always matches what happened on the cluster.
    /// </remarks>
    /// <typeparam name="T">The type of the result returned by the command.</typeparam>
    /// <param name="command">The Kusto command to be executed.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task representing the asynchronous operation.
    /// The task result contains the command's result of type <typeparamref name="T"/>, or null when the command's
    /// <see cref="IKustoCommand{T}.ReadResult"/> returns null.</returns>
    /// <exception cref="Exception">
    /// Thrown when the command fails, as it is. Usually a <see cref="KustoException"/>, or a
    /// <see cref="System.Text.Json.JsonException"/> when the command ran but its result can't be mapped.
    /// </exception>
    /// <exception cref="OperationCanceledException">
    /// Thrown when <paramref name="cancellationToken"/> is cancelled before the command is sent, or the
    /// command fails while it is cancelled.
    /// </exception>
    Task<T?> ExecuteCommand<T>(
        IKustoCommand<T> command,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Executes a Kusto command asynchronously, with the given options, and returns its result of type <typeparamref name="T"/>.
    /// </summary>
    /// <remarks>
    /// The Kusto SDK cannot cancel a control command, so <paramref name="cancellationToken"/> is checked
    /// before the command is sent; a command that has started runs to completion. The outcome you see
    /// therefore always matches what happened on the cluster. A command is only sent again when the cluster
    /// throttled it and <see cref="AtcCommandOptions.ThrottledRetryDelays"/> has waits.
    /// </remarks>
    /// <typeparam name="T">The type of the result returned by the command.</typeparam>
    /// <param name="command">The Kusto command to be executed.</param>
    /// <param name="options">The command options, or <see langword="null"/> to use the defaults.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task representing the asynchronous operation.
    /// The task result contains the command's result of type <typeparamref name="T"/>, or null when the command's
    /// <see cref="IKustoCommand{T}.ReadResult"/> returns null.</returns>
    /// <exception cref="Exception">
    /// Thrown when the command fails, as it is. Usually a <see cref="KustoException"/>, or a
    /// <see cref="System.Text.Json.JsonException"/> when the command ran but its result can't be mapped.
    /// </exception>
    /// <exception cref="OperationCanceledException">
    /// Thrown when <paramref name="cancellationToken"/> is cancelled before the command is sent or while it waits to be
    /// retried, or the
    /// command fails while it is cancelled.
    /// </exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <see cref="AtcCommandOptions.CommandTimeout"/> is not more than zero and at most 1 hour,
    /// or <see cref="AtcCommandOptions.ThrottledRetryDelays"/> has a negative wait.
    /// </exception>
    Task<T?> ExecuteCommand<T>(
        IKustoCommand<T> command,
        AtcCommandOptions? options,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Executes a Kusto query asynchronously using a script handler created by the factory, and returns the result of type <typeparamref name="T"/>.
    /// </summary>
    /// <typeparam name="T">The type of the result returned by the query.</typeparam>
    /// <param name="query">The Kusto query to be executed.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task representing the asynchronous operation.
    /// The task result contains the query result of type <typeparamref name="T"/>, or null when the query's
    /// <see cref="IKustoQuery{T}.ReadResult"/> returns null.</returns>
    /// <exception cref="Exception">
    /// Thrown when the query fails. Temporary errors are retried first (see the README's Retries section); the
    /// exception that remains is thrown as it is. Usually a <see cref="KustoException"/>, for example a
    /// <see cref="SemanticException"/> for an unknown column, or a <see cref="KustoServiceException"/> when the
    /// cluster can't be reached. Not always: a query that is cancelled on the cluster fails with the SDK's
    /// <c>UtilsException</c>, and a result that can't be mapped with a <see cref="System.Text.Json.JsonException"/>.
    /// </exception>
    /// <exception cref="OperationCanceledException">Thrown when <paramref name="cancellationToken"/> is cancelled.</exception>
    Task<T?> ExecuteQuery<T>(
        IKustoQuery<T> query,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Executes a Kusto query asynchronously using a script handler created by the factory, and returns the result of type <typeparamref name="T"/>.
    /// </summary>
    /// <typeparam name="T">The type of the result returned by the query.</typeparam>
    /// <param name="query">The Kusto query to be executed.</param>
    /// <param name="options">The query options, or <see langword="null"/> to use the defaults.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task representing the asynchronous operation.
    /// The task result contains the query result of type <typeparamref name="T"/>, or null when the query's
    /// <see cref="IKustoQuery{T}.ReadResult"/> returns null.</returns>
    /// <exception cref="Exception">
    /// Thrown when the query fails. Temporary errors are retried first (see the README's Retries section); the
    /// exception that remains is thrown as it is. Usually a <see cref="KustoException"/>, for example a
    /// <see cref="SemanticException"/> for an unknown column, or a <see cref="KustoServiceException"/> when the
    /// cluster can't be reached. Not always: a query that is cancelled on the cluster fails with the SDK's
    /// <c>UtilsException</c>, and a result that can't be mapped with a <see cref="System.Text.Json.JsonException"/>.
    /// </exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <see cref="AtcQueryOptionsBase.QueryTimeout"/> is not more than zero and at most 1 hour.
    /// </exception>
    /// <exception cref="OperationCanceledException">Thrown when <paramref name="cancellationToken"/> is cancelled.</exception>
    Task<T?> ExecuteQuery<T>(
        IKustoQuery<T> query,
        AtcQueryOptions? options,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Executes a Kusto query asynchronously using a script handler created by the factory, and returns a paginated result set.
    /// </summary>
    /// <typeparam name="T">The type of items in the result set.</typeparam>
    /// <param name="query">The Kusto query to be executed.</param>
    /// <param name="sessionId">An optional session ID for tracking the query execution.</param>
    /// <param name="pageSize">The number of items per page in the result set.</param>
    /// <param name="continuationToken">An optional token to continue fetching results from a previous query execution.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>
    /// A task representing the asynchronous operation. The task result contains the page, or null when
    /// <paramref name="continuationToken"/> is not a valid continuation token.
    /// </returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="pageSize"/> is zero or negative.</exception>
    /// <exception cref="Exception">
    /// Thrown when the query fails. Temporary errors are retried first (see the README's Retries section); the
    /// exception that remains is thrown as it is. Usually a <see cref="KustoException"/>, for example a
    /// <see cref="SemanticException"/> for an unknown column, or a <see cref="KustoServiceException"/> when the
    /// cluster can't be reached. Not always: a query that is cancelled on the cluster fails with the SDK's
    /// <c>UtilsException</c>, and a result that can't be mapped with a <see cref="System.Text.Json.JsonException"/>.
    /// </exception>
    /// <exception cref="OperationCanceledException">Thrown when <paramref name="cancellationToken"/> is cancelled.</exception>
    Task<PagedResult<T>?> ExecutePagedQuery<T>(
        IKustoQuery<IReadOnlyList<T>> query,
        string? sessionId,
        int? pageSize,
        string? continuationToken,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Executes a Kusto query asynchronously using a script handler created by the factory, and returns a paginated result set.
    /// </summary>
    /// <typeparam name="T">The type of items in the result set.</typeparam>
    /// <param name="query">The Kusto query to be executed.</param>
    /// <param name="sessionId">An optional session ID for tracking the query execution.</param>
    /// <param name="pageSize">The number of items per page in the result set.</param>
    /// <param name="continuationToken">An optional token to continue fetching results from a previous query execution.</param>
    /// <param name="options">The paged query options, e.g. to include the total count, or <see langword="null"/> to use the defaults.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>
    /// A task representing the asynchronous operation. The task result contains the page, or null when
    /// <paramref name="continuationToken"/> is not a valid continuation token.
    /// </returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="pageSize"/> is zero or negative.</exception>
    /// <exception cref="Exception">
    /// Thrown when the query fails. Temporary errors are retried first (see the README's Retries section); the
    /// exception that remains is thrown as it is. Usually a <see cref="KustoException"/>, for example a
    /// <see cref="SemanticException"/> for an unknown column, or a <see cref="KustoServiceException"/> when the
    /// cluster can't be reached. Not always: a query that is cancelled on the cluster fails with the SDK's
    /// <c>UtilsException</c>, and a result that can't be mapped with a <see cref="System.Text.Json.JsonException"/>.
    /// </exception>
    /// <exception cref="OperationCanceledException">Thrown when <paramref name="cancellationToken"/> is cancelled.</exception>
    Task<PagedResult<T>?> ExecutePagedQuery<T>(
        IKustoQuery<IReadOnlyList<T>> query,
        string? sessionId,
        int? pageSize,
        string? continuationToken,
        AtcPagedQueryOptions? options,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Executes a streaming query and returns a result containing both the rows and optional frame data
    /// (e.g. header, table schema, and completion summary).
    /// </summary>
    /// <typeparam name="T">The type to which each row is mapped.</typeparam>
    /// <param name="query">The Kusto streaming query to execute.</param>
    /// <param name="options">The streaming options, or <see langword="null"/> to use the defaults.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>
    /// A task representing the asynchronous operation. The task result contains a <see cref="StreamingQueryResult{T}"/>
    /// with the rows and additional frame data, or null if no result is available.
    /// </returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <see cref="AtcQueryOptionsBase.QueryTimeout"/> is not more than zero and at most 1 hour.
    /// </exception>
    /// <exception cref="OperationCanceledException">Thrown when <paramref name="cancellationToken"/> is cancelled.</exception>
    Task<StreamingQueryResult<T>?> ExecuteBufferedStreamingQuery<T>(
        IKustoStreamingQuery<T> query,
        AtcStreamingQueryOptions? options,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Executes a streaming query using the default streaming options and returns a result containing both
    /// the rows and optional frame data (e.g. header, table schema, and completion summary).
    /// </summary>
    /// <typeparam name="T">The type to which each row is mapped.</typeparam>
    /// <param name="query">The Kusto streaming query to execute.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>
    /// A task representing the asynchronous operation. The task result contains a <see cref="StreamingQueryResult{T}"/>
    /// with the rows and additional frame data, or null if no result is available.
    /// </returns>
    /// <exception cref="OperationCanceledException">Thrown when <paramref name="cancellationToken"/> is cancelled.</exception>
    Task<StreamingQueryResult<T>?> ExecuteBufferedStreamingQuery<T>(
        IKustoStreamingQuery<T> query,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Executes a streaming query and returns an asynchronous stream of rows.
    /// This overload returns only the rows, without any additional frame data.
    /// </summary>
    /// <typeparam name="T">The type to which each row is mapped.</typeparam>
    /// <param name="query">The Kusto streaming query to execute.</param>
    /// <param name="options">The streaming options, or <see langword="null"/> to use the defaults.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>
    /// An asynchronous stream of rows mapped to type <typeparamref name="T"/>.
    /// </returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <see cref="AtcQueryOptionsBase.QueryTimeout"/> is not more than zero and at most 1 hour.
    /// </exception>
    /// <exception cref="OperationCanceledException">Thrown when <paramref name="cancellationToken"/> is cancelled.</exception>
    IAsyncEnumerable<T> ExecuteStreamingQuery<T>(
        IKustoStreamingQuery<T> query,
        AtcStreamingQueryOptions? options,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Executes a streaming query and returns an asynchronous stream of rows.
    /// This overload returns only the rows, without any additional frame data.
    /// </summary>
    /// <typeparam name="T">The type to which each row is mapped.</typeparam>
    /// <param name="query">The Kusto streaming query to execute.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>
    /// An asynchronous stream of rows mapped to type <typeparamref name="T"/>.
    /// </returns>
    /// <exception cref="OperationCanceledException">Thrown when <paramref name="cancellationToken"/> is cancelled.</exception>
    IAsyncEnumerable<T> ExecuteStreamingQuery<T>(
        IKustoStreamingQuery<T> query,
        CancellationToken cancellationToken = default);
}
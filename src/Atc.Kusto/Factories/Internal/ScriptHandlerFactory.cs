namespace Atc.Kusto.Factories.Internal;

/// <inheritdoc />
internal sealed class ScriptHandlerFactory : IScriptHandlerFactory
{
    private static readonly TimeSpan MinPagedResultExpiration = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan MaxPagedResultExpiration = TimeSpan.FromHours(24);

    /// <summary>
    /// The longest timeout Kusto allows. The cluster lowers a longer one to this without an error.
    /// </summary>
    private static readonly TimeSpan MaxServerTimeout = TimeSpan.FromHours(1);

    private readonly ILoggerFactory loggerFactory;
    private readonly ResiliencePipeline resiliencePipeline;
    private readonly IQueryIdProvider queryIdProvider;
    private readonly IKustoClientProvider clientProvider;
    private readonly IOptionsMonitor<AtcKustoOptions> optionsMonitor;
    private readonly TimeProvider timeProvider;

    public ScriptHandlerFactory(
        ILoggerFactory loggerFactory,
        [FromKeyedServices(Constants.ResiliencePipelineKey)] ResiliencePipeline resiliencePipeline,
        IQueryIdProvider queryIdProvider,
        IKustoClientProvider clientProvider,
        IOptionsMonitor<AtcKustoOptions> optionsMonitor,
        TimeProvider timeProvider)
    {
        this.loggerFactory = loggerFactory;
        this.resiliencePipeline = resiliencePipeline;
        this.queryIdProvider = queryIdProvider;
        this.clientProvider = clientProvider;
        this.optionsMonitor = optionsMonitor;
        this.timeProvider = timeProvider;
    }

    /// <inheritdoc />
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <see cref="AtcCommandOptions.CommandTimeout"/> is not more than zero and at most 1 hour,
    /// or <see cref="AtcCommandOptions.ThrottledRetryDelays"/> has a negative wait.
    /// </exception>
    public IScriptHandler Create(
        IKustoCommand command,
        string? connectionName = null,
        string? databaseName = null,
        AtcCommandOptions? options = null)
    {
        options ??= new AtcCommandOptions();
        ValidateCommandOptions(options);

        return new SimpleCommandHandler(
            CreateCommandRetryPipeline(options),
            clientProvider.GetAdminClient(
                connectionName,
                databaseName),
            command,
            options);
    }

    /// <inheritdoc />
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <see cref="AtcCommandOptions.CommandTimeout"/> is not more than zero and at most 1 hour,
    /// or <see cref="AtcCommandOptions.ThrottledRetryDelays"/> has a negative wait.
    /// </exception>
    public IScriptHandler<T> Create<T>(
        IKustoCommand<T> command,
        string? connectionName = null,
        string? databaseName = null,
        AtcCommandOptions? options = null)
    {
        options ??= new AtcCommandOptions();
        ValidateCommandOptions(options);

        return new SimpleCommandHandler<T>(
            CreateCommandRetryPipeline(options),
            clientProvider.GetAdminClient(
                connectionName,
                databaseName),
            command,
            GetSerializerOptions(connectionName),
            options);
    }

    /// <inheritdoc />
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <see cref="AtcQueryOptionsBase.QueryTimeout"/> is not more than zero and at most 1 hour.
    /// </exception>
    public IScriptHandler<T> Create<T>(
        IKustoQuery<T> query,
        string? connectionName = null,
        string? databaseName = null,
        AtcQueryOptions? options = null)
    {
        options ??= new AtcQueryOptions();
        ValidateQueryOptions(options);

        return new SimpleQueryHandler<T>(
            loggerFactory.CreateLogger<SimpleQueryHandler<T>>(),
            resiliencePipeline,
            clientProvider.GetAdminClient(
                connectionName,
                databaseName),
            clientProvider.GetQueryClient(
                connectionName,
                databaseName),
            query,
            GetSerializerOptions(connectionName),
            options);
    }

    /// <inheritdoc />
    /// <exception cref="InvalidOperationException">
    /// Thrown when <see cref="AtcKustoOptions.PagedResultExpiration"/> of the connection is not between 1 second and 24 hours.
    /// </exception>
    public IScriptHandler<PagedResult<T>> Create<T>(
        IKustoQuery<IReadOnlyList<T>> query,
        string? sessionId,
        int pageSize,
        string? continuationToken,
        string? connectionName = null,
        string? databaseName = null,
        AtcPagedQueryOptions? options = null)
    {
        var expiration = GetPagedResultExpiration(connectionName);

        return continuationToken is null
            ? new NewPagedStoredQueryHandler<T>(
                resiliencePipeline,
                queryIdProvider,
                clientProvider.GetAdminClient(
                    connectionName,
                    databaseName),
                query,
                GetSerializerOptions(connectionName),
                sessionId,
                pageSize,
                expiration,
                includeTotalCount: options?.IncludeTotalCount ?? false)
            : new ExistingPagedStoredQueryHandler<T>(
                loggerFactory.CreateLogger<ExistingPagedStoredQueryHandler<T>>(),
                resiliencePipeline,
                queryIdProvider,
                clientProvider.GetAdminClient(
                    connectionName,
                    databaseName),
                clientProvider.GetQueryClient(
                    connectionName,
                    databaseName),
                query,
                GetSerializerOptions(connectionName),
                sessionId,
                pageSize,
                expiration,
                continuationToken);
    }

    /// <inheritdoc />
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <see cref="AtcQueryOptionsBase.QueryTimeout"/> is not more than zero and at most 1 hour.
    /// </exception>
    public IScriptHandler<StreamingQueryResult<T>?> CreateBuffered<T>(
        IKustoStreamingQuery<T> query,
        string? connectionName = null,
        string? databaseName = null,
        AtcStreamingQueryOptions? options = null)
    {
        options ??= new AtcStreamingQueryOptions();
        ValidateQueryOptions(options);

        return new BufferedStreamingQueryHandler<T>(
            loggerFactory.CreateLogger<BufferedStreamingQueryHandler<T>>(),
            clientProvider.GetAdminClient(
                connectionName,
                databaseName),
            clientProvider.GetQueryClient(
                connectionName,
                databaseName),
            query,
            GetSerializerOptions(connectionName),
            options);
    }

    /// <inheritdoc />
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <see cref="AtcQueryOptionsBase.QueryTimeout"/> is not more than zero and at most 1 hour.
    /// </exception>
    public IStreamingScriptHandler<T?> Create<T>(
        IKustoStreamingQuery<T> query,
        string? connectionName = null,
        string? databaseName = null,
        AtcStreamingQueryOptions? options = null)
    {
        options ??= new AtcStreamingQueryOptions();
        ValidateQueryOptions(options);

        return new StreamingQueryHandler<T?>(
            loggerFactory.CreateLogger<StreamingQueryHandler<T?>>(),
            clientProvider.GetAdminClient(
                connectionName,
                databaseName),
            clientProvider.GetQueryClient(
                connectionName,
                databaseName),
            query,
            GetSerializerOptions(connectionName),
            options);
    }

    /// <summary>
    /// Checks the options before anything is sent to the cluster.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <see cref="AtcCommandOptions.CommandTimeout"/> is not more than zero and at most 1 hour,
    /// or <see cref="AtcCommandOptions.ThrottledRetryDelays"/> has a negative wait.
    /// </exception>
    private static void ValidateCommandOptions(AtcCommandOptions options)
    {
        if (!IsValidServerTimeout(options.CommandTimeout))
        {
            throw new ArgumentOutOfRangeException(
                nameof(options),
                $"{nameof(AtcCommandOptions.CommandTimeout)} must be more than zero and at most 1 hour, but was {options.CommandTimeout}.");
        }

        if (options.ThrottledRetryDelays?.Any(delay => delay < TimeSpan.Zero) == true)
        {
            throw new ArgumentOutOfRangeException(
                nameof(options),
                $"{nameof(AtcCommandOptions.ThrottledRetryDelays)} can't have a negative wait.");
        }
    }

    /// <inheritdoc cref="ValidateCommandOptions" path="/summary" />
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <see cref="AtcQueryOptionsBase.QueryTimeout"/> is not more than zero and at most 1 hour.
    /// </exception>
    private static void ValidateQueryOptions(AtcQueryOptionsBase options)
    {
        if (!IsValidServerTimeout(options.QueryTimeout))
        {
            throw new ArgumentOutOfRangeException(
                nameof(options),
                $"{nameof(AtcQueryOptionsBase.QueryTimeout)} must be more than zero and at most 1 hour, but was {options.QueryTimeout}.");
        }
    }

    private static bool IsValidServerTimeout(TimeSpan? timeout)
        => timeout is null ||
           (timeout > TimeSpan.Zero && timeout <= MaxServerTimeout);

    /// <summary>
    /// Creates the pipeline that retries the command when the cluster throttles it.
    /// </summary>
    private ResiliencePipeline CreateCommandRetryPipeline(
        AtcCommandOptions options)
        => CommandRetryPipeline.Create(
            options.ThrottledRetryDelays,
            timeProvider,
            loggerFactory.CreateLogger<ResiliencePipeline>());

    /// <summary>
    /// Gets <see cref="AtcKustoOptions.PagedResultExpiration"/> of the connection.
    /// </summary>
    /// <exception cref="InvalidOperationException">Thrown when it is not between 1 second and 24 hours.</exception>
    private TimeSpan GetPagedResultExpiration(string? connectionName)
    {
        var expiration = optionsMonitor
            .Get(connectionName)
            .PagedResultExpiration;

        if (expiration < MinPagedResultExpiration ||
            expiration > MaxPagedResultExpiration)
        {
            throw new InvalidOperationException(
                $"{nameof(AtcKustoOptions.PagedResultExpiration)} must be between 1 second and 24 hours, but was {expiration}.");
        }

        return expiration;
    }

    /// <summary>
    /// Gets <see cref="AtcKustoOptions.SerializerOptions"/> of the connection.
    /// </summary>
    private JsonSerializerOptions GetSerializerOptions(string? connectionName)
        => optionsMonitor
            .Get(connectionName)
            .SerializerOptions;
}
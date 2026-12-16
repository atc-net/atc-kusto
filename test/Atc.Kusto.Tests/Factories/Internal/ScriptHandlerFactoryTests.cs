namespace Atc.Kusto.Tests.Factories.Internal;

public sealed class ScriptHandlerFactoryTests
{
    private readonly IKustoClientProvider clientProvider = Substitute.For<IKustoClientProvider>();
    private readonly IOptionsMonitor<AtcKustoOptions> optionsMonitor = Substitute.For<IOptionsMonitor<AtcKustoOptions>>();
    private readonly FakeTimeProvider timeProvider = new();
    private readonly ScriptHandlerFactory sut;

    public ScriptHandlerFactoryTests()
    {
        optionsMonitor
            .Get(Arg.Any<string?>())
            .Returns(new AtcKustoOptions());

        sut = new ScriptHandlerFactory(
            NullLoggerFactory.Instance,
            ResiliencePipeline.Empty,
            Substitute.For<IQueryIdProvider>(),
            clientProvider,
            optionsMonitor,
            timeProvider);
    }

    [Theory, AutoNSubstituteData]
    internal void Create_Command_ShouldReturnSimpleCommandHandler(
        IKustoCommand command)
    {
        // Act
        var actual = sut.Create(command);

        // Assert
        Assert.NotNull(actual);
        Assert.IsType<SimpleCommandHandler>(actual);
    }

    [Theory, AutoNSubstituteData]
    internal async Task Create_Command_Retries_A_Throttled_Command_With_The_Waits_From_The_Options(
        IKustoCommand command,
        ICslAdminProvider adminProvider,
        IDataReader reader,
        CancellationToken cancellationToken)
    {
        // Arrange
        var requestIds = new List<string>();
        var attempts = 0;

        adminProvider
            .ExecuteControlCommandAsync(
                Arg.Any<string?>(),
                Arg.Any<string>(),
                Arg.Do<ClientRequestProperties>(p => requestIds.Add(p.ClientRequestId)))
            .Returns(_ => ++attempts < 3
                ? Task.FromException<IDataReader>(ThrottlingErrors.CommandRejected())
                : Task.FromResult(reader));

        clientProvider
            .GetAdminClient(Arg.Any<string?>(), Arg.Any<string?>())
            .Returns(adminProvider);

        var options = new AtcCommandOptions
        {
            ThrottledRetryDelays = [TimeSpan.FromSeconds(15), TimeSpan.FromSeconds(30), TimeSpan.FromMinutes(1)],
        };

        // Act
        var execution = sut
            .Create(command, options: options)
            .Execute(cancellationToken);

        await timeProvider.AdvanceUntilCompleted(execution);

        // Assert
        await execution;
        attempts.Should().Be(3);
        requestIds.Should().HaveCount(3).And.OnlyHaveUniqueItems();
    }

    [Theory, AutoNSubstituteData]
    internal void Create_Command_Throws_When_A_Wait_Is_Negative(
        IKustoCommand command)
    {
        // Arrange
        var options = new AtcCommandOptions
        {
            ThrottledRetryDelays = [TimeSpan.FromSeconds(15), TimeSpan.FromSeconds(-1)],
        };

        // Act
        var act = () => sut.Create(command, options: options);

        // Assert
        act.Should()
            .Throw<ArgumentOutOfRangeException>()
            .WithParameterName("options")
            .WithMessage("*ThrottledRetryDelays*");
    }

    [Theory]
    [InlineAutoNSubstituteData(0)]
    [InlineAutoNSubstituteData(-5)]
    [InlineAutoNSubstituteData(3601)]
    internal void Create_Command_Throws_When_The_Timeout_Is_Not_Between_Zero_And_One_Hour(
        int timeoutInSeconds,
        IKustoCommand command)
    {
        // Arrange
        var options = new AtcCommandOptions { CommandTimeout = TimeSpan.FromSeconds(timeoutInSeconds) };

        // Act
        var act = () => sut.Create(command, options: options);

        // Assert
        act.Should()
            .Throw<ArgumentOutOfRangeException>()
            .WithParameterName("options")
            .WithMessage("*CommandTimeout*");
    }

    [Theory]
    [InlineAutoNSubstituteData(1)]
    [InlineAutoNSubstituteData(3600)]
    internal void Create_Command_Accepts_A_Timeout_Up_To_One_Hour(
        int timeoutInSeconds,
        IKustoCommand command)
    {
        // Arrange
        var options = new AtcCommandOptions { CommandTimeout = TimeSpan.FromSeconds(timeoutInSeconds) };

        // Act
        var actual = sut.Create(command, options: options);

        // Assert
        actual.Should().BeOfType<SimpleCommandHandler>();
    }

    [Theory, AutoNSubstituteData]
    internal void Create_Command_With_A_Result_Returns_A_SimpleCommandHandler_Of_T(
        IKustoCommand<int> command)
    {
        // Act
        var actual = sut.Create(command);

        // Assert
        actual.Should().BeOfType<SimpleCommandHandler<int>>();
    }

    [Theory, AutoNSubstituteData]
    internal void Create_Command_With_A_Result_Throws_When_A_Wait_Is_Negative(
        IKustoCommand<int> command)
    {
        // Arrange
        var options = new AtcCommandOptions { ThrottledRetryDelays = [TimeSpan.FromSeconds(-1)] };

        // Act
        var act = () => sut.Create(command, options: options);

        // Assert
        act.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("options");
    }

    [Theory]
    [InlineAutoNSubstituteData(0)]
    [InlineAutoNSubstituteData(-5)]
    [InlineAutoNSubstituteData(3601)]
    internal void Create_Command_With_A_Result_Throws_When_The_Timeout_Is_Not_Between_Zero_And_One_Hour(
        int timeoutInSeconds,
        IKustoCommand<int> command)
    {
        // Arrange
        var options = new AtcCommandOptions { CommandTimeout = TimeSpan.FromSeconds(timeoutInSeconds) };

        // Act
        var act = () => sut.Create(command, options: options);

        // Assert
        act.Should()
            .Throw<ArgumentOutOfRangeException>()
            .WithParameterName("options")
            .WithMessage("*CommandTimeout*");
    }

    [Theory, AutoNSubstituteData]
    internal void Create_Query_ShouldReturnSimpleQueryHandler(
        IKustoQuery<int> query)
    {
        // Act
        var actual = sut.Create(query);

        // Assert
        Assert.NotNull(actual);
        Assert.IsType<SimpleQueryHandler<int>>(actual);
    }

    [Theory, AutoNSubstituteData]
    internal void Create_PagedResult_ShouldReturnNewPagedStoredQueryHandler_WhenContinuationTokenIsNull(
        IKustoQuery<IReadOnlyList<int>> query,
        string sessionId,
        int pageSize)
    {
        // Act
        var actual = sut.Create(query, sessionId, pageSize, continuationToken: null);

        // Assert
        Assert.NotNull(actual);
        Assert.IsType<NewPagedStoredQueryHandler<int>>(actual);
    }

    [Theory, AutoNSubstituteData]
    internal void Create_PagedResult_ShouldReturnExistingPagedStoredQueryHandler_WhenContinuationTokenIsNotNull(
        IKustoQuery<IReadOnlyList<int>> query,
        string sessionId,
        int pageSize,
        string continuationToken)
    {
        // Act
        var actual = sut.Create(query, sessionId, pageSize, continuationToken);

        // Assert
        Assert.NotNull(actual);
        Assert.IsType<ExistingPagedStoredQueryHandler<int>>(actual);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(0.5)]
    [InlineData(-1)]
    [InlineData((24 * 60 * 60) + 1)]
    public void Create_PagedResult_Throws_When_The_PagedResultExpiration_Is_Not_Between_1_Second_And_24_Hours(
        double expirationSeconds)
    {
        // Arrange
        optionsMonitor
            .Get(Arg.Any<string?>())
            .Returns(new AtcKustoOptions { PagedResultExpiration = TimeSpan.FromSeconds(expirationSeconds) });

        var query = Substitute.For<IKustoQuery<IReadOnlyList<int>>>();

        // Act
        var act = () => sut.Create(query, sessionId: null, pageSize: 10, continuationToken: null);

        // Assert
        act.Should().Throw<InvalidOperationException>().WithMessage("*PagedResultExpiration*");
    }

    [Theory]
    [InlineData(1)]
    [InlineData(24 * 60 * 60)]
    public void Create_PagedResult_Accepts_A_PagedResultExpiration_Of_1_Second_Or_24_Hours(
        double expirationSeconds)
    {
        // Arrange
        optionsMonitor
            .Get(Arg.Any<string?>())
            .Returns(new AtcKustoOptions { PagedResultExpiration = TimeSpan.FromSeconds(expirationSeconds) });

        var query = Substitute.For<IKustoQuery<IReadOnlyList<int>>>();

        // Act
        var act = () => sut.Create(query, sessionId: null, pageSize: 10, continuationToken: null);

        // Assert
        act.Should().NotThrow();
    }

    [Fact]
    public async Task Create_PagedResult_Uses_The_PagedResultExpiration_Of_The_Connection()
    {
        // Arrange
        var adminProvider = Substitute.For<ICslAdminProvider>();
        clientProvider
            .GetAdminClient("sales", null)
            .Returns(adminProvider);

        optionsMonitor
            .Get("sales")
            .Returns(new AtcKustoOptions { PagedResultExpiration = TimeSpan.FromMinutes(90) });

        var query = Substitute.For<IKustoQuery<IReadOnlyList<int>>>();
        query.GetQueryText().Returns("Sales");

        var handler = sut.Create(
            query,
            sessionId: null,
            pageSize: 10,
            continuationToken: null,
            connectionName: "sales");

        // Act
        await handler.Execute(CancellationToken.None);

        // Assert
        await adminProvider
            .Received(1)
            .ExecuteControlCommandAsync(
                Arg.Any<string?>(),
                Arg.Is<string>(command => command.Contains("expiresAfter = 5400s", StringComparison.Ordinal)),
                Arg.Any<ClientRequestProperties>());
    }

    [Fact]
    public async Task Create_Query_Passes_The_SerializerOptions_Of_The_Connection_To_ReadResult()
    {
        // Arrange
        var connectionOptions = new AtcKustoOptions();
        optionsMonitor
            .Get("sales")
            .Returns(connectionOptions);

        var reader = Substitute.For<IDataReader>();
        var queryProvider = Substitute.For<ICslQueryProvider>();

        queryProvider
            .ExecuteQueryAsync(
                Arg.Any<string>(),
                Arg.Any<string>(),
                Arg.Any<ClientRequestProperties>(),
                Arg.Any<CancellationToken>())
            .Returns(reader);

        clientProvider
            .GetQueryClient("sales", null)
            .Returns(queryProvider);

        var query = Substitute.For<IKustoQuery<int>>();
        var handler = sut.Create(query, connectionName: "sales");

        // Act
        await handler.Execute(CancellationToken.None);

        // Assert
        query
            .Received(1)
            .ReadResult(reader, connectionOptions.SerializerOptions);
    }

    [Theory]
    [InlineAutoNSubstituteData(0)]
    [InlineAutoNSubstituteData(-5)]
    [InlineAutoNSubstituteData(3601)]
    internal void Create_Query_Throws_When_The_Timeout_Is_Not_Between_Zero_And_One_Hour(
        int timeoutInSeconds,
        IKustoQuery<int> query)
    {
        // Arrange
        var options = new AtcQueryOptions { QueryTimeout = TimeSpan.FromSeconds(timeoutInSeconds) };

        // Act
        var act = () => sut.Create(query, options: options);

        // Assert
        act.Should()
            .Throw<ArgumentOutOfRangeException>()
            .WithParameterName("options")
            .WithMessage("*QueryTimeout*");
    }

    [Theory]
    [InlineAutoNSubstituteData(0)]
    [InlineAutoNSubstituteData(-5)]
    [InlineAutoNSubstituteData(3601)]
    internal void Create_StreamingQuery_Throws_When_The_Timeout_Is_Not_Between_Zero_And_One_Hour(
        int timeoutInSeconds,
        IKustoStreamingQuery<int> query)
    {
        // Arrange
        var options = new AtcStreamingQueryOptions { QueryTimeout = TimeSpan.FromSeconds(timeoutInSeconds) };

        // Act
        var act = () => sut.Create(query, options: options);

        // Assert
        act.Should()
            .Throw<ArgumentOutOfRangeException>()
            .WithParameterName("options")
            .WithMessage("*QueryTimeout*");
    }

    [Theory]
    [InlineAutoNSubstituteData(0)]
    [InlineAutoNSubstituteData(-5)]
    [InlineAutoNSubstituteData(3601)]
    internal void CreateBuffered_Throws_When_The_Timeout_Is_Not_Between_Zero_And_One_Hour(
        int timeoutInSeconds,
        IKustoStreamingQuery<int> query)
    {
        // Arrange
        var options = new AtcStreamingQueryOptions { QueryTimeout = TimeSpan.FromSeconds(timeoutInSeconds) };

        // Act
        var act = () => sut.CreateBuffered(query, options: options);

        // Assert
        act.Should()
            .Throw<ArgumentOutOfRangeException>()
            .WithParameterName("options")
            .WithMessage("*QueryTimeout*");
    }

    [Theory]
    [InlineAutoNSubstituteData(1)]
    [InlineAutoNSubstituteData(3600)]
    internal void Create_Query_Accepts_A_Timeout_Up_To_One_Hour(
        int timeoutInSeconds,
        IKustoQuery<int> query)
    {
        // Arrange
        var options = new AtcQueryOptions { QueryTimeout = TimeSpan.FromSeconds(timeoutInSeconds) };

        // Act
        var actual = sut.Create(query, options: options);

        // Assert
        actual.Should().BeOfType<SimpleQueryHandler<int>>();
    }
}
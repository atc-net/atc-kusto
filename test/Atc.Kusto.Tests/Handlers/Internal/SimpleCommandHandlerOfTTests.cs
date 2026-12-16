namespace Atc.Kusto.Tests.Handlers.Internal;

public sealed class SimpleCommandHandlerOfTTests
{
    private readonly ICslAdminProvider adminProvider = Substitute.For<ICslAdminProvider>();
    private readonly IDataReader reader = Substitute.For<IDataReader>();
    private readonly IKustoCommand<string> command = Substitute.For<IKustoCommand<string>>();

    public SimpleCommandHandlerOfTTests()
    {
        command.GetQueryText().Returns(".show tables");

        adminProvider
            .ExecuteControlCommandAsync(
                Arg.Any<string?>(),
                Arg.Any<string>(),
                Arg.Any<ClientRequestProperties>())
            .Returns(reader);
    }

    [Fact]
    public async Task Execute_Returns_The_Result_The_Command_Reads()
    {
        // Arrange
        var serializerOptions = new JsonSerializerOptions();
        command.ReadResult(reader, serializerOptions).Returns("result");

        var sut = new SimpleCommandHandler<string>(
            ResiliencePipeline.Empty,
            adminProvider,
            command,
            serializerOptions,
            new AtcCommandOptions());

        // Act
        var actual = await sut.Execute(TestContext.Current.CancellationToken);

        // Assert
        actual.Should().Be("result");

        _ = adminProvider
            .Received(1)
            .ExecuteControlCommandAsync(
                Arg.Is<string?>(x => x == null),
                ".show tables",
                Arg.Any<ClientRequestProperties>());

        reader.Received(1).Dispose();
    }

    [Fact]
    public async Task Execute_Sends_The_Command_Options_As_Request_Properties()
    {
        // Arrange
        var sut = CreateSut(new AtcCommandOptions { CommandTimeout = TimeSpan.FromMinutes(30) });

        // Act
        await sut.Execute(TestContext.Current.CancellationToken);

        // Assert
        _ = adminProvider
            .Received(1)
            .ExecuteControlCommandAsync(
                Arg.Any<string?>(),
                Arg.Any<string>(),
                Arg.Is<ClientRequestProperties>(p => p.HasOption(ClientRequestProperties.OptionServerTimeout)));
    }

    [Fact]
    public async Task Execute_Does_Not_Send_The_Command_When_Already_Cancelled()
    {
        // Arrange
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        var sut = CreateSut();

        // Act
        var act = () => sut.Execute(cts.Token);

        // Assert
        await act.Should().ThrowAsync<OperationCanceledException>();
        adminProvider.ReceivedCalls().Should().BeEmpty();
    }

    [Theory]
    [MemberData(nameof(CancellationTestData.SdkCancellationErrors), MemberType = typeof(CancellationTestData))]
    public async Task Execute_Throws_OperationCanceledException_When_The_Sdk_Fails_After_The_Caller_Cancelled(
        Exception sdkError)
    {
        // Arrange
        using var cts = new CancellationTokenSource();

        adminProvider
            .ExecuteControlCommandAsync(
                Arg.Any<string?>(),
                Arg.Any<string>(),
                Arg.Any<ClientRequestProperties>())
            .Returns(_ => CancellationTestData.CancelThenThrow<IDataReader>(cts.CancelAsync, sdkError));

        var sut = CreateSut();

        // Act
        var act = () => sut.Execute(cts.Token);

        // Assert
        var thrown = await act.Should().ThrowAsync<OperationCanceledException>();
        thrown.Which.InnerException.Should().BeSameAs(sdkError);
        thrown.Which.CancellationToken.Should().Be(cts.Token);
    }

    [Fact]
    public async Task Execute_Does_Not_Send_The_Command_Again_When_Its_Result_Cannot_Be_Read()
    {
        // Arrange - even an error that is retried when the cluster reports it
        command
            .ReadResult(Arg.Any<IDataReader>(), Arg.Any<JsonSerializerOptions>())
            .Throws(ThrottlingErrors.CommandRejected());

        var pipeline = CommandRetryPipeline.Create([TimeSpan.Zero], new FakeTimeProvider(), NullLogger.Instance);
        var sut = new SimpleCommandHandler<string>(
            pipeline,
            adminProvider,
            command,
            KustoJsonSerializerOptions.Default,
            new AtcCommandOptions());

        // Act
        var act = () => sut.Execute(TestContext.Current.CancellationToken);

        // Assert
        await act.Should().ThrowAsync<KustoRequestThrottledException>();

        _ = adminProvider
            .Received(1)
            .ExecuteControlCommandAsync(
                Arg.Any<string?>(),
                Arg.Any<string>(),
                Arg.Any<ClientRequestProperties>());
    }

    private SimpleCommandHandler<string> CreateSut(
        AtcCommandOptions? options = null)
        => new(
            ResiliencePipeline.Empty,
            adminProvider,
            command,
            KustoJsonSerializerOptions.Default,
            options ?? new AtcCommandOptions());
}
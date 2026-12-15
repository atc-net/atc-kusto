namespace Atc.Kusto.Tests.Utilities.Internal;

public sealed class CommandRetryPipelineTests
{
    private static readonly TimeSpan[] Delays = [TimeSpan.FromSeconds(15), TimeSpan.FromSeconds(30)];

    private readonly FakeTimeProvider timeProvider = new();

    public static TheoryData<Exception> ErrorsThatAreNotRetried()
        =>
        [
            new KustoServiceException(),
            new KustoServiceTimeoutException(),
            new KustoQuotaExceededException(),
            new HttpRequestException(),
            new TimeoutException(),
            ThrottlingErrors.ScriptAborted(),
            ThrottlingErrors.WithBody("not JSON"),
            ThrottlingErrors.WithBody("[]"),
            ThrottlingErrors.WithBody("{}"),
            ThrottlingErrors.WithBody("{ \"error\": \"text\" }"),
            ThrottlingErrors.WithBody("{ \"error\": { \"@type\": 1 } }"),
            ThrottlingErrors.WithBody("{ \"error\": { \"@type\": \"Kusto.Exceptions.SomeOtherThrottledException\" } }"),
            new KustoRequestThrottledException(),
        ];

    [Fact]
    public async Task A_Throttled_Command_Is_Retried_Once_Per_Wait_Before_The_Error_Is_Thrown()
    {
        // Arrange
        var error = ThrottlingErrors.CommandRejected();
        var sut = CommandRetryPipeline.Create(Delays, timeProvider, NullLogger.Instance);
        var attempts = 0;

        // Act
        var execution = sut
            .ExecuteAsync(
                _ =>
                {
                    attempts++;
                    throw error;
                },
                TestContext.Current.CancellationToken)
            .AsTask();

        await timeProvider.AdvanceUntilCompleted(execution);

        // Assert
        (await execution.Invoking(e => e).Should().ThrowAsync<KustoRequestThrottledException>())
            .Which.Should().BeSameAs(error);

        attempts.Should().Be(3);
    }

    [Fact]
    public async Task A_Throttled_Command_Is_Retried_After_The_First_Wait()
    {
        // Arrange
        var sut = CommandRetryPipeline.Create(Delays, timeProvider, NullLogger.Instance);
        var attempts = 0;

        // Act
        var execution = sut
            .ExecuteAsync(
                _ =>
                {
                    attempts++;
                    return attempts == 1
                        ? throw ThrottlingErrors.CommandRejected()
                        : ValueTask.CompletedTask;
                },
                TestContext.Current.CancellationToken)
            .AsTask();

        // Assert
        timeProvider.Advance(Delays[0] - TimeSpan.FromTicks(1));
        attempts.Should().Be(1);

        timeProvider.Advance(TimeSpan.FromTicks(1));
        await execution;
        attempts.Should().Be(2);
    }

    [Theory]
    [MemberData(nameof(ErrorsThatAreNotRetried))]
    public async Task Any_Other_Error_Is_Not_Retried(Exception error)
    {
        // Arrange
        var sut = CommandRetryPipeline.Create(Delays, timeProvider, NullLogger.Instance);
        var attempts = 0;

        // Act
        var execution = sut
            .ExecuteAsync(
                _ =>
                {
                    attempts++;
                    throw error;
                },
                TestContext.Current.CancellationToken)
            .AsTask();

        await timeProvider.AdvanceUntilCompleted(execution);

        // Assert
        (await execution.Invoking(e => e).Should().ThrowAsync<Exception>())
            .Which.Should().BeSameAs(error);

        attempts.Should().Be(1);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_Throttled_Command_Is_Not_Retried_Without_Waits(
        bool isNull)
    {
        // Arrange
        var sut = CommandRetryPipeline.Create(isNull ? null : [], timeProvider, NullLogger.Instance);
        var attempts = 0;

        // Act
        var act = async () => await sut.ExecuteAsync(
            _ =>
            {
                attempts++;
                throw ThrottlingErrors.CommandRejected();
            },
            TestContext.Current.CancellationToken);

        // Assert
        await act.Should().ThrowAsync<KustoRequestThrottledException>();
        attempts.Should().Be(1);
    }

    [Fact]
    public async Task Cancelling_During_A_Wait_Stops_Without_Another_Try()
    {
        // Arrange - the clock stands still, so the wait only ends when it is cancelled
        var sut = CommandRetryPipeline.Create(Delays, timeProvider, NullLogger.Instance);
        using var cts = new CancellationTokenSource();
        var attempts = 0;

        var execution = sut
            .ExecuteAsync(
                _ =>
                {
                    attempts++;
                    throw ThrottlingErrors.CommandRejected();
                },
                cts.Token)
            .AsTask();

        // Act
        execution.IsCompleted.Should().BeFalse();
        await cts.CancelAsync();

        // Assert
        await execution.Invoking(e => e).Should().ThrowAsync<OperationCanceledException>();
        attempts.Should().Be(1);
    }

    [Fact]
    public async Task A_Throttled_Command_Is_Not_Retried_Once_The_Caller_Has_Cancelled()
    {
        // Arrange
        var sut = CommandRetryPipeline.Create(Delays, timeProvider, NullLogger.Instance);
        using var cts = new CancellationTokenSource();
        var attempts = 0;

        // Act
        var act = async () => await sut.ExecuteAsync(
            async _ =>
            {
                attempts++;
                await cts.CancelAsync();
                throw ThrottlingErrors.CommandRejected();
            },
            cts.Token);

        // Assert
        await act.Should().ThrowAsync<KustoRequestThrottledException>();
        attempts.Should().Be(1);
    }

    [Fact]
    public async Task Each_Retry_Is_Logged_As_A_Warning()
    {
        // Arrange
        var logger = new RecordingLogger<ResiliencePipeline>();
        var sut = CommandRetryPipeline.Create(Delays, timeProvider, logger);

        // Act
        var execution = sut
            .ExecuteAsync(
                _ => throw ThrottlingErrors.CommandRejected(),
                TestContext.Current.CancellationToken)
            .AsTask();

        await timeProvider.AdvanceUntilCompleted(execution);

        // Assert
        await execution.Invoking(e => e).Should().ThrowAsync<KustoRequestThrottledException>();

        logger.Entries.Should().HaveCount(2);
        logger.Entries.Should().OnlyContain(e => e.Level == Microsoft.Extensions.Logging.LogLevel.Warning);
        logger.Entries[0].Message.Should().EndWith("Delaying for 15 seconds, then making retry 1 of 2");
        logger.Entries[1].Message.Should().EndWith("Delaying for 30 seconds, then making retry 2 of 2");
    }
}
namespace Atc.Kusto.Tests;

internal static class FakeTimeProviderExtensions
{
    /// <summary>
    /// Moves the clock forward until <paramref name="execution"/> has completed.
    /// </summary>
    /// <remarks>
    /// A retry starts its wait after the previous try, which runs on the thread pool, so the clock
    /// moves in steps rather than once.
    /// </remarks>
    /// <param name="timeProvider">The clock to move.</param>
    /// <param name="execution">The task that waits on the clock.</param>
    public static async Task AdvanceUntilCompleted(
        this FakeTimeProvider timeProvider,
        Task execution)
    {
        for (var step = 0; step < 1_000 && !execution.IsCompleted; step++)
        {
            timeProvider.Advance(TimeSpan.FromMinutes(1));
            await Task.Delay(TimeSpan.FromMilliseconds(1), cancellationToken: TestContext.Current.CancellationToken);
        }
    }
}
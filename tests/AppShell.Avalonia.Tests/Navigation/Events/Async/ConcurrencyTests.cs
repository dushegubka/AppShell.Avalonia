namespace AppShell.Avalonia.Tests.Navigation.Events.Async;

using AwesomeAssertions;
using global::Avalonia.Headless.XUnit;
using global::AppShell.Avalonia.Navigation.Events;
using global::AppShell.Avalonia.Tests.Navigation.Pages.Support;

public sealed class ConcurrencyTests
{
    private static readonly TimeSpan _timeout = TimeSpan.FromSeconds(5);

    [AvaloniaTheory]
    [InlineData(EventExecution.Background)]
    [InlineData(EventExecution.UI)]
    public async Task Latest_CancelsRunningAndKeepsOnlyNewestWithoutOverlap(EventExecution execution)
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        var entered = new TaskCompletionSource<CancellationToken>(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var second = new TaskCompletionSource<string?>(TaskCreationOptions.RunContinuationsAsynchronously);
        var calls = 0;
        await using var sub = fixture.Session.NavigationEvents.SubscribeAsync<SectionChanged>(async (change, token) =>
        {
            if (Interlocked.Increment(ref calls) == 1)
            {
                entered.SetResult(token);
                await release.Task.WaitAsync(_timeout);
            }
            else
            {
                second.TrySetResult(change.Current?.Value);
            }
        }, concurrency: EventConcurrency.Latest, execution: execution);

        // Act
        fixture.Shell.SelectedIndex = 1;
        var first = await entered.Task.WaitAsync(_timeout);
        fixture.Shell.SelectedIndex = 0;
        fixture.Shell.SelectedIndex = 1;
        var overlapped = second.Task.IsCompleted;
        release.SetResult();

        // Assert
        first.IsCancellationRequested.Should().BeTrue();
        overlapped.Should().BeFalse();
        (await second.Task.WaitAsync(_timeout)).Should().Be("other");
        calls.Should().Be(2);
    }

    [AvaloniaFact]
    public async Task Sequential_FullQueueDiscardsNewArrivalsAndKeepsOrder()
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var done = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var calls = new List<string?>();
        await using var sub = fixture.Session.NavigationEvents.SubscribeAsync<SectionChanged>(async (change, token) =>
        {
            calls.Add(change.Current?.Value);
            entered.TrySetResult();
            await release.Task.WaitAsync(_timeout, token);
            if (calls.Count == 3)
            {
                done.TrySetResult();
            }
        }, concurrency: EventConcurrency.Sequential, execution: EventExecution.Background, queueCapacity: 2);

        // Act
        fixture.Shell.SelectedIndex = 1;
        await entered.Task.WaitAsync(_timeout);
        fixture.Shell.SelectedIndex = 0;
        fixture.Shell.SelectedIndex = 1;
        fixture.Shell.SelectedIndex = 0;
        release.SetResult();
        await done.Task.WaitAsync(_timeout);

        // Assert
        sub.DroppedCount.Should().Be(1);
        calls.Should().Equal("other", "main", "other");
    }

    [AvaloniaFact]
    public async Task Parallel_UsesConfiguredLimitAndOneBoundedQueue()
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        var two = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var finished = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var entered = 0;
        var completed = 0;
        await using var sub = fixture.Session.NavigationEvents.SubscribeAsync<SectionChanged>(async (_, token) =>
            {
                if (Interlocked.Increment(ref entered) == 2)
                {
                    two.TrySetResult();
                }

                await release.Task.WaitAsync(_timeout, token);
                if (Interlocked.Increment(ref completed) == 3)
                {
                    finished.TrySetResult();
                }
            }, concurrency: EventConcurrency.Parallel, execution: EventExecution.Background,
            maxConcurrency: 2, queueCapacity: 1);

        // Act
        fixture.Shell.SelectedIndex = 1;
        fixture.Shell.SelectedIndex = 0;
        await two.Task.WaitAsync(_timeout);
        fixture.Shell.SelectedIndex = 1;
        fixture.Shell.SelectedIndex = 0;
        var active = Volatile.Read(ref entered);
        release.SetResult();
        await finished.Task.WaitAsync(_timeout);

        // Assert
        active.Should().Be(2);
        entered.Should().Be(3);
        sub.DroppedCount.Should().Be(1);
    }
}

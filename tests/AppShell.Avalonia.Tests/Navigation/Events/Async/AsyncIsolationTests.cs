namespace AppShell.Avalonia.Tests.Navigation.Events.Async;

using AwesomeAssertions;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Threading;
using global::AppShell.Avalonia.Navigation.Events;
using global::AppShell.Avalonia.Tests.Navigation.Pages.Support;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Lifecycle;

public sealed class AsyncIsolationTests
{
    private static readonly TimeSpan _timeout = TimeSpan.FromSeconds(5);

    [AvaloniaFact]
    public async Task WhileActive_CancelsWhenHiddenAndResubscribesExactlyOnce()
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        var life = new ShellLifecycle();
        var calls = 0;
        var started = new TaskCompletionSource<CancellationToken>(TaskCreationOptions.RunContinuationsAsynchronously);
        var resumed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        life.SubscribeAsync<NavigationRejected>(fixture.Session.NavigationEvents, (_, token) =>
        {
            if (++calls == 1)
            {
                started.SetResult(token);
                return Task.Delay(Timeout.Infinite, token);
            }

            resumed.TrySetResult();
            return Task.CompletedTask;
        }, EventConcurrency.Sequential, EventExecution.UI, LifecyclePolicies.WhileActive);
        AppShell.SetLifecycle(fixture.Section, life);

        // Act
        await fixture.Session.Navigation.SelectSectionAsync(new("unknown"));
        var first = await started.Task.WaitAsync(_timeout);
        fixture.Shell.SelectedIndex = 1;
        await fixture.Session.Navigation.SelectSectionAsync(new("unknown"));
        await Dispatcher.UIThread.InvokeAsync(static () => { }, DispatcherPriority.Background);
        fixture.Shell.SelectedIndex = 0;
        await fixture.Session.Navigation.SelectSectionAsync(new("unknown"));

        // Assert
        first.IsCancellationRequested.Should().BeTrue();
        await resumed.Task.WaitAsync(_timeout);
        calls.Should().Be(2);
    }

    [AvaloniaFact]
    public async Task Dispose_WaitsForCancellationCallbacksAndIsIdempotent()
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        using var release = new ManualResetEventSlim();
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var inCallback = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var sub = fixture.Session.NavigationEvents.SubscribeAsync<SectionChanged>((_, token) =>
        {
            token.Register(() =>
            {
                inCallback.TrySetResult(Dispatcher.UIThread.CheckAccess());
                release.Wait(_timeout);
            });
            started.SetResult();
            return Task.Delay(Timeout.Infinite, token);
        }, EventConcurrency.SkipWhileBusy, EventExecution.Background);
        fixture.Shell.SelectedIndex = 1;
        await started.Task.WaitAsync(_timeout);

        // Act
        sub.Dispose();
        var closing = sub.DisposeAsync().AsTask();
        var onUi = await inCallback.Task.WaitAsync(_timeout);
        var finishedEarly = closing.IsCompleted;
        release.Set();
        await closing.WaitAsync(_timeout);

        // Assert
        onUi.Should().BeFalse();
        finishedEarly.Should().BeFalse();
        await sub.DisposeAsync().AsTask().WaitAsync(_timeout);
    }

    [AvaloniaFact]
    public async Task UiFailure_ReportsOnDispatcherAfterAsyncBoundary()
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var reported = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        await using var sub = fixture.Session.NavigationEvents.SubscribeAsync<SectionChanged>(async (_, _) =>
            {
                started.SetResult();
                await gate.Task;
                throw new FormatException();
            }, EventConcurrency.Sequential, EventExecution.UI,
            onError: _ => reported.TrySetResult(Dispatcher.UIThread.CheckAccess()));

        // Act
        fixture.Shell.SelectedIndex = 1;
        await started.Task.WaitAsync(_timeout);
        gate.SetResult();

        // Assert
        (await reported.Task.WaitAsync(_timeout)).Should().BeTrue();
    }
}

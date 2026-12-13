namespace AppShell.Avalonia.Tests.Navigation.Events.Async;

using AwesomeAssertions;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Threading;
using global::AppShell.Avalonia.Navigation.Events;
using global::AppShell.Avalonia.Tests.Navigation.Pages.Support;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Lifecycle;

public sealed class CancellationTests
{
    private static readonly TimeSpan _timeout = TimeSpan.FromSeconds(4);

    [AvaloniaFact]
    public async Task Disposal_DoesNotCancelPreviouslyCompletedRuns()
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        var previousCanceled = false;
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var count = 0;
        var sub = fixture.Session.NavigationEvents.SubscribeAsync<SectionChanged>((_, token) =>
        {
            if (++count == 1)
            {
                token.Register(() => previousCanceled = true);
                return Task.CompletedTask;
            }

            started.TrySetResult();
            return Task.Delay(Timeout.Infinite, token);
        }, EventConcurrency.Sequential, EventExecution.Background);

        // Act
        fixture.Shell.SelectedIndex = 1;
        fixture.Shell.SelectedIndex = 0;
        await started.Task.WaitAsync(_timeout);
        await sub.DisposeAsync().AsTask().WaitAsync(_timeout);

        // Assert
        previousCanceled.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task DisposeFromInsideCallback_DoesNotWaitForItself()
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        var done = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        IAsyncEventSubscription? sub = null;
        sub = fixture.Session.NavigationEvents.SubscribeAsync<SectionChanged>(async (_, token) =>
        {
            await Task.Yield();
            await sub!.DisposeAsync().AsTask().WaitAsync(_timeout);
            done.TrySetResult(token.IsCancellationRequested);
        }, EventConcurrency.Sequential, EventExecution.Background, onError: error => done.TrySetException(error));

        // Act
        fixture.Shell.SelectedIndex = 1;

        // Assert
        (await done.Task.WaitAsync(_timeout)).Should().BeTrue();
        await sub.DisposeAsync().AsTask().WaitAsync(_timeout);
    }

    [AvaloniaFact]
    public async Task DisposeSessionFromHandler_RejectsSelfWaitBeforeClosingWindow()
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        var session = fixture.Session;
        var failure = new TaskCompletionSource<Exception>(TaskCreationOptions.RunContinuationsAsynchronously);
        await using var sub = session.NavigationEvents.SubscribeAsync<SectionChanged>(
            (_, _) => session.DisposeAsync().AsTask().WaitAsync(_timeout),
            EventConcurrency.Sequential, EventExecution.Background, onError: error => failure.TrySetResult(error));

        // Act
        fixture.Shell.SelectedIndex = 1;

        // Assert
        (await failure.Task.WaitAsync(_timeout)).Should().BeOfType<InvalidOperationException>();
    }

    [AvaloniaFact]
    public async Task BackgroundError_LifecycleFailureIsDeliveredOnUi()
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        var life = new ShellLifecycle();
        var failure = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        life.Failed += (_, _) => failure.TrySetResult(Dispatcher.UIThread.CheckAccess());
        life.SubscribeAsync<SectionChanged>(fixture.Session.NavigationEvents, (_, _) => throw new FormatException(),
            EventConcurrency.Sequential, EventExecution.Background);
        AppShell.SetLifecycle(fixture.Section, life);

        // Act
        fixture.Shell.SelectedIndex = 1;

        // Assert
        (await failure.Task.WaitAsync(_timeout)).Should().BeTrue();
    }
}

namespace AppShell.Avalonia.Tests.Navigation.Events.Async;

using AwesomeAssertions;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Threading;
using global::AppShell.Avalonia.Navigation.Events;
using global::AppShell.Avalonia.Tests.Navigation.Pages.Support;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;

public sealed class AsyncDeliveryTests
{
    private static readonly TimeSpan _timeout = TimeSpan.FromSeconds(5);

    [AvaloniaTheory]
    [InlineData(EventExecution.Background)]
    [InlineData(EventExecution.UI)]
    public async Task ScheduledHandlers_DoNotInheritThePublisherReentryMarker(EventExecution execution)
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        var publishing = new AsyncLocal<bool>();
        var observed = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        await using var sub = fixture.Session.NavigationEvents.SubscribeAsync<SectionChanged>((_, _) =>
        {
            observed.SetResult(publishing.Value);
            return Task.CompletedTask;
        }, EventConcurrency.Sequential, execution);

        // Act
        publishing.Value = true;
        fixture.Shell.SelectedIndex = 1;
        publishing.Value = false;

        // Assert
        (await observed.Task.WaitAsync(_timeout)).Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task Background_BlockedFileHandlerDoesNotBlockAnotherTransition()
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        using var release = new ManualResetEventSlim();
        var entered = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var calls = 0;
        await using var sub = fixture.Session.NavigationEvents.SubscribeAsync<PagePushed>((_, token) =>
        {
            Interlocked.Increment(ref calls);
            entered.TrySetResult(Dispatcher.UIThread.CheckAccess());
            if (!release.Wait(_timeout, token))
            {
                throw new TimeoutException();
            }

            return Task.CompletedTask;
        }, concurrency: EventConcurrency.SkipWhileBusy, execution: EventExecution.Background);

        // Act
        try
        {
            var first = await fixture.Session.Navigation.PushAsync(new ShellPageRequest("first")).WaitAsync(_timeout);
            var onUi = await entered.Task.WaitAsync(_timeout);
            var second = await fixture.Session.Navigation.PushAsync(new ShellPageRequest("second")).WaitAsync(_timeout);

            // Assert
            first.Should().Be(NavigationResult.Completed);
            second.Should().Be(NavigationResult.Completed);
            onUi.Should().BeFalse();
            calls.Should().Be(1);
        }
        finally
        {
            release.Set();
        }
    }

    [AvaloniaFact]
    public async Task Ui_QueuesEvenTheSynchronousPartOfTheHandler()
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        var seen = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        await using var sub = fixture.Session.NavigationEvents.SubscribeAsync<SectionChanged>((_, _) =>
        {
            seen.SetResult(Dispatcher.UIThread.CheckAccess());
            return Task.CompletedTask;
        }, execution: EventExecution.UI, concurrency: EventConcurrency.Sequential);

        // Act
        fixture.Shell.SelectedIndex = 1;

        // Assert
        seen.Task.IsCompleted.Should().BeFalse();
        (await seen.Task.WaitAsync(_timeout)).Should().BeTrue();
    }

    [AvaloniaFact]
    public async Task DisposalBeforeUiDispatch_PreventsPendingWork()
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        var calls = 0;
        var sub = fixture.Session.NavigationEvents.SubscribeAsync<SectionChanged>((_, _) =>
        {
            calls++;
            return Task.CompletedTask;
        }, execution: EventExecution.UI, concurrency: EventConcurrency.Sequential);

        // Act
        fixture.Shell.SelectedIndex = 1;
        sub.Dispose();
        await sub.DisposeAsync().AsTask().WaitAsync(_timeout);
        fixture.Shell.SelectedIndex = 0;
        Dispatcher.UIThread.RunJobs();

        // Assert
        calls.Should().Be(0);
    }

    [AvaloniaFact]
    public async Task AsyncHandler_CanNavigateFromItsOwnSession()
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        var done = new TaskCompletionSource<NavigationResult>(TaskCreationOptions.RunContinuationsAsynchronously);
        var navigation = fixture.Session.Navigation;
        await using var sub = fixture.Session.NavigationEvents.SubscribeAsync<PagePushed>(
            async (_, token) => { done.SetResult(await navigation.GoBackAsync(token)); }, execution: EventExecution.UI,
            concurrency: EventConcurrency.Sequential);

        // Act
        await navigation.PushAsync(new ShellPageRequest("first")).WaitAsync(_timeout);

        // Assert
        (await done.Task.WaitAsync(_timeout)).Should().Be(NavigationResult.Completed);
        fixture.Section.StackDepth.Should().Be(1);
    }
}

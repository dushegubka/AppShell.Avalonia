namespace AppShell.Avalonia.Tests.Navigation.Events.Async;

using AwesomeAssertions;
using global::Avalonia.Headless.XUnit;
using global::AppShell.Avalonia.Navigation.Events;
using global::AppShell.Avalonia.Tests.Navigation.Pages.Support;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Lifecycle;
using global::AppShell.Avalonia.Navigation.Contracts;

public sealed class SubscriptionLifetimeTests
{
    private static readonly TimeSpan _timeout = TimeSpan.FromSeconds(5);

    [AvaloniaFact]
    public async Task HandlerCannotWaitForItsOwnPageRelease()
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        var session = fixture.Session;
        var life = new ShellLifecycle();
        var page = new global::Avalonia.Controls.ContentPage();
        var error = new TaskCompletionSource<Exception>(TaskCreationOptions.RunContinuationsAsynchronously);
        life.SubscribeAsync<NavigationRejected>(session.NavigationEvents, async (_, _) =>
        {
            await session.Navigation.GoBackAsync();
            await session.WhenPagesReleasedAsync().WaitAsync(_timeout);
        }, EventConcurrency.Sequential, EventExecution.Background, onError: exception => error.TrySetResult(exception));
        AppShell.SetLifecycle(page, life);
        await session.Navigation.PushAsync(new global::AppShell.Avalonia.Navigation.Pages.ShellPageRequest(page));

        // Act
        await session.Navigation.SelectSectionAsync(new("missing"));

        // Assert
        (await error.Task.WaitAsync(_timeout + _timeout)).Should().BeOfType<InvalidOperationException>();
        await session.WhenPagesReleasedAsync().WaitAsync(_timeout);
    }

    [AvaloniaFact]
    public async Task Parallel_OneThrowingCancellationReportsOneFailure()
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        var calls = 0;
        var errors = 0;
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var sub = fixture.Session.NavigationEvents.SubscribeAsync<SectionChanged>(async (_, token) =>
            {
                var index = Interlocked.Increment(ref calls);
                if (index == 1)
                {
                    token.Register(() => throw new FormatException());
                }

                if (index == 2)
                {
                    entered.SetResult();
                }

                await Task.Delay(Timeout.Infinite, token);
            }, EventConcurrency.Parallel, EventExecution.UI, maxConcurrency: 2,
            onError: _ => Interlocked.Increment(ref errors));

        // Act
        fixture.Shell.SelectedIndex = 1;
        fixture.Shell.SelectedIndex = 0;
        await entered.Task.WaitAsync(_timeout);
        await sub.DisposeAsync().AsTask().WaitAsync(_timeout);

        // Assert
        errors.Should().Be(1);
    }

    [AvaloniaFact]
    public async Task SessionClose_CancelsAndWaitsWithoutInvokingQueuedWork()
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        var entered = new TaskCompletionSource<CancellationToken>(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var calls = 0;
        await using var sub = fixture.Session.NavigationEvents.SubscribeAsync<SectionChanged>((_, token) =>
        {
            Interlocked.Increment(ref calls);
            entered.TrySetResult(token);
            return release.Task.WaitAsync(_timeout);
        }, EventConcurrency.Sequential, EventExecution.Background);
        fixture.Shell.SelectedIndex = 1;
        var active = await entered.Task.WaitAsync(_timeout);
        fixture.Shell.SelectedIndex = 0;

        // Act
        fixture.Window.Close();
        var closing = fixture.Session.DisposeAsync().AsTask();
        var canceled = active.IsCancellationRequested;
        var drainedEarly = closing.IsCompleted;
        release.SetResult();
        await closing.WaitAsync(_timeout);

        // Assert
        canceled.Should().BeTrue();
        drainedEarly.Should().BeFalse();
        calls.Should().Be(1);
    }

    [AvaloniaFact]
    public async Task RemovedPage_DrainsBeforeReleasingItsServices()
    {
        // Arrange
        var page = new RegisteredPage(new object());
        var scope = new TrackingServiceScope(new PageProvider(page));
        await using var fixture = new PageScopeNavigationFixture(pageScopeFactory: new ScopeFactory(scope));
        var life = new ShellLifecycle();
        var entered = new TaskCompletionSource<CancellationToken>(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        life.SubscribeAsync<NavigationRejected>(fixture.Session.NavigationEvents, (_, token) =>
        {
            entered.SetResult(token);
            return release.Task.WaitAsync(_timeout);
        }, concurrency: EventConcurrency.Sequential, execution: EventExecution.Background);
        AppShell.SetLifecycle(page, life);
        await fixture.Session.Navigation.PushAsync<RegisteredPage>();
        await fixture.Session.Navigation.SelectSectionAsync(new("unknown"));
        var active = await entered.Task.WaitAsync(_timeout);

        // Act
        var result = await fixture.Session.Navigation.GoBackAsync().WaitAsync(_timeout);
        var releasedEarly = scope.DisposeCount;
        var canceled = active.IsCancellationRequested;
        release.SetResult();
        await fixture.Session.WhenPagesReleasedAsync().WaitAsync(_timeout);

        // Assert
        result.Should().Be(NavigationResult.Completed);
        canceled.Should().BeTrue();
        releasedEarly.Should().Be(0);
        scope.DisposeCount.Should().Be(1);
    }

    [AvaloniaFact]
    public async Task HandlerFailure_IsReportedAndNextEventStillRuns()
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        var seen = new TaskCompletionSource<Exception>(TaskCreationOptions.RunContinuationsAsynchronously);
        var recovered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var failure = new FormatException();
        var count = 0;
        await using var sub = fixture.Session.NavigationEvents.SubscribeAsync<SectionChanged>(async (_, _) =>
        {
            await Task.Yield();
            if (++count == 1)
            {
                throw failure;
            }

            recovered.SetResult();
        }, EventConcurrency.Sequential, EventExecution.Background, onError: error => seen.TrySetResult(error));

        // Act
        fixture.Shell.SelectedIndex = 1;
        fixture.Shell.SelectedIndex = 0;
        await recovered.Task.WaitAsync(_timeout);

        // Assert
        (await seen.Task.WaitAsync(_timeout)).Should().BeSameAs(failure);
    }
}

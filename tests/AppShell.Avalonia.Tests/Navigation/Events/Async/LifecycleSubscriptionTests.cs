namespace AppShell.Avalonia.Tests.Navigation.Events.Async;

using AwesomeAssertions;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Threading;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Lifecycle;
using global::AppShell.Avalonia.Navigation.Events;
using global::AppShell.Avalonia.Tests.Navigation.Pages.Support;

public sealed class LifecycleSubscriptionTests
{
    [AvaloniaTheory]
    [InlineData(EventConcurrency.Sequential)]
    [InlineData(EventConcurrency.Parallel)]
    [InlineData(EventConcurrency.SkipWhileBusy)]
    [InlineData(EventConcurrency.Latest)]
    public async Task Subscribe_DroppedCountSurvivesReactivationAndStopsWithOwner(EventConcurrency mode)
    {
        // Arrange
        await using var owner = new PageScopeNavigationFixture();
        await using var source = new PageScopeNavigationFixture();
        var life = new ShellLifecycle();
        var calls = 0;
        var stats = life.Subscribe<SectionChanged>(source.Session.NavigationEvents, (_, _) =>
        {
            calls++;
            return Task.CompletedTask;
        }, mode, EventExecution.UI, LifecyclePolicies.WhileCurrent, queueCapacity: 0, maxConcurrency: 1);
        AppShell.SetLifecycle(owner.Section, life);

        // Act
        stats.DroppedCount.Should().Be(0);
        Burst(source);
        stats.DroppedCount.Should().Be(1);
        owner.Shell.SelectedIndex = 1;
        Dispatcher.UIThread.RunJobs();
        Burst(source);
        stats.DroppedCount.Should().Be(1);
        owner.Shell.SelectedIndex = 0;
        Dispatcher.UIThread.RunJobs();
        Burst(source);

        // Assert
        stats.DroppedCount.Should().Be(2);
        calls.Should().Be(2);
        await owner.Session.DisposeAsync().AsTask().WaitAsync(PageScopeNavigationFixture.Timeout);
        Burst(source);
        stats.DroppedCount.Should().Be(2);
        calls.Should().Be(2);
    }

    [AvaloniaFact]
    public async Task Subscribe_BusyBackgroundHandler_ReportsDropsWithoutOwningItsLifetime()
    {
        // Arrange
        await using var f = new PageScopeNavigationFixture();
        var life = new ShellLifecycle();
        var entered = new TaskCompletionSource<CancellationToken>(TaskCreationOptions.RunContinuationsAsynchronously);
        var timeout = PageScopeNavigationFixture.Timeout;
        var stats = life.Subscribe<SectionChanged>(f.Session.NavigationEvents, (_, token) =>
        {
            entered.TrySetResult(token);
            return Task.Delay(Timeout.Infinite, token);
        }, EventConcurrency.SkipWhileBusy, EventExecution.Background);
        AppShell.SetLifecycle(f.Section, life);
        f.Shell.SelectedIndex = 1;
        var running = await entered.Task.WaitAsync(timeout);

        // Act
        f.Shell.SelectedIndex = 0;
        var duringDelivery = stats.DroppedCount;
        await f.Session.DisposeAsync().AsTask().WaitAsync(timeout);

        // Assert
        duringDelivery.Should().Be(1);
        stats.DroppedCount.Should().Be(1);
        running.IsCancellationRequested.Should().BeTrue();
    }

    [AvaloniaFact]
    public async Task Subscribe_TwoListeners_DoNotShareDroppedEvents()
    {
        // Arrange
        await using var f = new PageScopeNavigationFixture();
        var life = new ShellLifecycle();
        var events = f.Session.NavigationEvents;
        var narrow = life.Subscribe<SectionChanged>(events, static (_, _) => Task.CompletedTask,
            EventConcurrency.Sequential, EventExecution.UI, queueCapacity: 0);
        var buffered = life.Subscribe<SectionChanged>(events, static (_, _) => Task.CompletedTask,
            EventConcurrency.Sequential, EventExecution.UI, queueCapacity: 1);
        AppShell.SetLifecycle(f.Section, life);

        // Act
        Burst(f);

        // Assert
        narrow.DroppedCount.Should().Be(1);
        buffered.DroppedCount.Should().Be(0);
    }

    private static void Burst(PageScopeNavigationFixture source)
    {
        source.Shell.SelectedIndex = 1;
        source.Shell.SelectedIndex = 0;
        Dispatcher.UIThread.RunJobs();
    }
}

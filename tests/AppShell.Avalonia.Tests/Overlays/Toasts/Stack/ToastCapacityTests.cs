namespace AppShell.Avalonia.Tests.Overlays.Toasts.Stack;

using global::Avalonia;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Threading;
using AwesomeAssertions;
using global::AppShell.Avalonia.Overlays.Results;
using global::AppShell.Avalonia.Overlays.Toasts;
using global::AppShell.Avalonia.Tests.Overlays.Toasts.Stack.Support;

public sealed class ToastCapacityTests
{
    [AvaloniaFact]
    public async Task MaximumVisibleToasts_QueuesAllPlacementsAndStartsEachTimerOnShow()
    {
        // Arrange
        await using var fixture = new ToastTimingFixture(1);
        var duration = TimeSpan.FromSeconds(4);
        var first = fixture.Session.Toasts.ShowAsync("first", duration);
        var second = fixture.Session.Toasts.ShowAtAsync("second", new Point(24, 64), duration);
        var third = fixture.Session.Toasts.ShowAsync("third", duration);
        Dispatcher.UIThread.RunJobs();

        // Assert
        fixture.Host.Toasts.Should().ContainSingle().Which.Content.Should().Be("first");
        fixture.Host.PositionedToasts.Should().BeEmpty();
        fixture.Clock.Timers.Should().ContainSingle();
        second.IsCompleted.Should().BeFalse();
        third.IsCompleted.Should().BeFalse();

        // Act
        fixture.Clock.Timers[0].InvokeCallback();

        // Assert
        (await first.WaitAsync(TimeSpan.FromSeconds(5))).Should().Be(OverlayDismissal.TimedOut);
        fixture.Host.Toasts.Should().ContainSingle().Which.Content.Should().Be("second");
        fixture.Host.PositionedToasts.Should().ContainSingle();
        fixture.Clock.Timers.Should().HaveCount(2);
        fixture.Clock.Timers[1].Delay.Should().Be(duration);

        // Act
        fixture.Host.Toasts[0].DismissCommand.Execute(null);

        // Assert
        (await second.WaitAsync(TimeSpan.FromSeconds(5))).Should().Be(OverlayDismissal.Dismissed);
        fixture.Host.Toasts.Should().ContainSingle().Which.Content.Should().Be("third");
        fixture.Clock.Timers.Should().HaveCount(3);
    }

    [AvaloniaFact]
    public async Task ReplacingQueuedKeyedToast_PreservesItsPlaceInQueue()
    {
        // Arrange
        await using var fixture = new ToastTimingFixture(1);
        var key = new ToastKey("export");
        _ = fixture.Session.Toasts.ShowAsync("active");
        var old = fixture.Session.Toasts.ShowAsync(key, "old");
        _ = fixture.Session.Toasts.ShowAsync("later");
        Dispatcher.UIThread.RunJobs();

        // Act
        var replacement = fixture.Session.Toasts.ShowAtAsync(key, "replacement", new Point(20, 40));

        // Assert
        (await old.WaitAsync(TimeSpan.FromSeconds(5))).Should().Be(OverlayDismissal.Replaced);
        fixture.Host.Toasts.Should().ContainSingle().Which.Content.Should().Be("active");
        fixture.Clock.Timers.Should().ContainSingle();

        // Act
        fixture.Host.Toasts[0].DismissCommand.Execute(null);

        // Assert
        fixture.Host.Toasts.Should().ContainSingle().Which.Content.Should().Be("replacement");
        fixture.Host.PositionedToasts.Should().ContainSingle();
        replacement.IsCompleted.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task ReducingLimit_PausesVisibleTimeAndResumesItWhenThereIsRoom()
    {
        // Arrange
        await using var fixture = new ToastTimingFixture(2);
        var duration = TimeSpan.FromSeconds(10);
        _ = fixture.Session.Toasts.ShowAsync("first", duration);
        var second = fixture.Session.Toasts.ShowAsync("second", duration);
        Dispatcher.UIThread.RunJobs();
        var originalTimer = fixture.Clock.Timers[1];
        fixture.Clock.Advance(TimeSpan.FromSeconds(3));

        // Act
        fixture.Host.MaxVisibleToasts = 1;

        // Assert
        fixture.Host.Toasts.Should().ContainSingle().Which.Content.Should().Be("first");
        originalTimer.IsDisposed.Should().BeTrue();
        second.IsCompleted.Should().BeFalse();

        // Act
        fixture.Clock.Advance(TimeSpan.FromSeconds(30));
        originalTimer.InvokeCallback();
        Dispatcher.UIThread.RunJobs();
        fixture.Host.MaxVisibleToasts = 2;

        // Assert
        fixture.Host.Toasts.Select(toast => toast.Content).Should().Equal("first", "second");
        fixture.Clock.Timers.Should().HaveCount(3);
        fixture.Clock.Timers[2].Delay.Should().Be(TimeSpan.FromSeconds(7));
        second.IsCompleted.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task QueuedToast_CanCancelAndRemainingQueueClosesWithHost()
    {
        // Arrange
        await using var fixture = new ToastTimingFixture(1);
        fixture.Host.MaxVisibleInteractiveToasts = 0;
        using var cancellation = new CancellationTokenSource();
        var active = fixture.Session.Toasts.ShowAsync("active");
        var cancelled = fixture.Session.Toasts.ShowAsync("cancelled", cancellationToken: cancellation.Token);
        var queued = fixture.Session.Toasts.ShowAsync<int, string>(3, static context => context.Input);
        Dispatcher.UIThread.RunJobs();

        // Act
        cancellation.Cancel();

        // Assert
        (await cancelled.WaitAsync(TimeSpan.FromSeconds(5))).Should().Be(OverlayDismissal.Cancelled);
        fixture.Host.Toasts.Should().ContainSingle().Which.Content.Should().Be("active");
        fixture.Session.Navigation.CanGoBack.Should().BeFalse();

        // Act
        fixture.Window.Close();

        // Assert
        (await active.WaitAsync(TimeSpan.FromSeconds(5))).Should().Be(OverlayDismissal.HostClosed);
        (await queued.WaitAsync(TimeSpan.FromSeconds(5))).Should()
            .Be(new OverlayResult<string>.Closed(OverlayDismissal.HostClosed));
        fixture.Host.Toasts.Should().BeEmpty();
        fixture.Clock.Timers.Should().ContainSingle();
    }

    [AvaloniaFact]
    public async Task ReducingLimit_AfterVisibleTimeExpired_CompletesQueuedTimer()
    {
        // Arrange
        await using var fixture = new ToastTimingFixture(1);
        var duration = TimeSpan.FromSeconds(4);
        var toast = fixture.Session.Toasts.ShowAsync("expired", duration);
        Dispatcher.UIThread.RunJobs();
        fixture.Clock.Advance(duration);
        fixture.Clock.Timers[0].InvokeCallback();

        // Act
        fixture.Host.MaxVisibleToasts = 0;

        // Assert
        (await toast.WaitAsync(TimeSpan.FromSeconds(5))).Should().Be(OverlayDismissal.TimedOut);
        fixture.Host.Toasts.Should().BeEmpty();
    }
}

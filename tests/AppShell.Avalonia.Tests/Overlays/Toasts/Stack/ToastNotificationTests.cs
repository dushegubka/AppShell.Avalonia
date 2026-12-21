namespace AppShell.Avalonia.Tests.Overlays.Toasts.Stack;

using AwesomeAssertions;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Threading;
using global::AppShell.Avalonia.Overlays.Toasts;
using Support;

public sealed class ToastNotificationTests
{
    [AvaloniaFact]
    public async Task Notify_ReturnsWhileToastIsVisible_UsesSessionTimeoutAndCancellation()
    {
        // Arrange
        var timeout = TimeSpan.FromSeconds(3);
        await using var f = new ToastTimingFixture(1, timeout);
        using var stop = new CancellationTokenSource();

        // Act
        f.Session.Toasts.Notify("saved", stop.Token);
        Dispatcher.UIThread.RunJobs();

        // Assert
        f.Host.Toasts.Should().ContainSingle().Which.Content.Should().Be("saved");
        f.Clock.Timers.Should().ContainSingle().Which.Delay.Should().Be(timeout);
        stop.Cancel();
        Dispatcher.UIThread.RunJobs();
        f.Host.Toasts.Should().BeEmpty();
        f.Clock.Timers.Single().IsDisposed.Should().BeTrue();
    }

    [AvaloniaFact]
    public async Task Notify_FullStack_DoesNotEvictOrphanOrBypassLimits()
    {
        // Arrange
        await using var f = new ToastTimingFixture(1);
        f.Host.MaxPendingToasts = 0;
        f.Session.Toasts.Notify("first");
        Dispatcher.UIThread.RunJobs();

        // Act
        f.Session.Toasts.Notify("second");
        Dispatcher.UIThread.RunJobs();

        // Assert
        f.Host.Toasts.Should().ContainSingle().Which.Content.Should().Be("first");
        f.Window.Close();
        f.Clock.Timers.Single().IsDisposed.Should().BeTrue();
    }

    [AvaloniaFact]
    public async Task Notify_InvalidLifetime_ThrowsBeforeDispatch()
    {
        // Arrange
        await using var f = new ToastTimingFixture(1);

        // Act
        var toasts = f.Session.Toasts;
        Action notify = () => toasts.Notify("invalid", TimeSpan.Zero);

        // Assert
        notify.Should().Throw<ArgumentOutOfRangeException>();
        f.Host.Toasts.Should().BeEmpty();
    }
}

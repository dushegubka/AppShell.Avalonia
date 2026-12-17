namespace AppShell.Avalonia.Tests.Overlays.Toasts.Stack;

using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::AppShell.Avalonia.Themes;
using global::Avalonia.Threading;
using AwesomeAssertions;
using global::AppShell.Avalonia.Navigation.Session;
using global::AppShell.Avalonia.Overlays.Hosting;
using global::AppShell.Avalonia.Overlays.Results;
using global::AppShell.Avalonia.Overlays.Toasts;
using global::AppShell.Avalonia.Tests.Overlays.Toasts.Stack.Support;

public sealed class ToastTimingTests
{
    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ShowAt_PositionFirst_PreservesCoordinatesAndAwaitsDismissal(bool keyed)
    {
        // Arrange
        await using var fixture = new ToastTimingFixture(1);
        using var stop = new CancellationTokenSource();
        var position = new Point(38, 72);
        var key = new ToastKey("notice");
        var toasts = fixture.Session.Toasts;
        var timeout = TimeSpan.FromSeconds(5);

        // Act
        var pending = keyed
            ? toasts.ShowAtAsync(position, key, "ready", cancellationToken: stop.Token)
            : toasts.ShowAtAsync(position, "ready", cancellationToken: stop.Token);
        Dispatcher.UIThread.RunJobs();

        // Assert
        pending.IsCompleted.Should().BeFalse();
        fixture.Host.Toasts.Should().ContainSingle().Which.ToastPosition.Should().Be(position);
        if (keyed)
        {
            (await toasts.UpdateAsync(key, "updated").WaitAsync(timeout)).Should().BeTrue();
            fixture.Host.Toasts.Single().ToastPosition.Should().Be(position);
        }

        stop.Cancel();
        (await pending.WaitAsync(timeout)).Should().Be(OverlayDismissal.Cancelled);
        fixture.Host.Toasts.Should().BeEmpty();
    }

    [AvaloniaFact]
    public async Task Update_KeepsTheSameToastAndChangesItsRemainingDuration()
    {
        await using var fixture = new ToastTimingFixture(1);
        var key = new ToastKey("export");
        var shown = fixture.Session.Toasts.ShowAsync(key, "saving");
        Dispatcher.UIThread.RunJobs();
        var before = fixture.Host.Toasts.Should().ContainSingle().Which;
        var duration = TimeSpan.FromSeconds(15);

        (await fixture.Session.Toasts.UpdateAsync(key, "saving", duration, progress: 0.6)).Should().BeTrue();
        before.HasProgress.Should().BeTrue();
        before.Progress.Should().Be(0.6);
        (await fixture.Session.Toasts.UpdateAsync(key, "saved")).Should().BeTrue();

        fixture.Host.Toasts.Should().ContainSingle().Which.Should().BeSameAs(before);
        before.Content.Should().Be("saved");
        before.HasProgress.Should().BeFalse();
        shown.IsCompleted.Should().BeFalse();
        fixture.Clock.Timers.Last().Delay.Should().Be(duration);
    }

    [AvaloniaTheory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public async Task TextToast_UsesSessionDefaultDuration(bool keyed, bool positioned)
    {
        // Arrange
        var duration = TimeSpan.FromSeconds(9);
        await using var fixture = new ToastTimingFixture(1, duration);
        var key = new ToastKey("notice");
        var position = new Point(20, 40);
        var toasts = fixture.Session.Toasts;

        // Act
        _ = (keyed, positioned) switch
        {
            (false, false) => toasts.ShowAsync("message"),
            (false, true) => toasts.ShowAtAsync(position, "message"),
            (true, false) => toasts.ShowAsync(key, "message"),
            (true, true) => toasts.ShowAtAsync(position, key, "message")
        };
        Dispatcher.UIThread.RunJobs();

        // Assert
        fixture.Clock.Timers.Should().ContainSingle().Which.Delay.Should().Be(duration);
    }

    [AvaloniaFact]
    public async Task TextToast_ConfiguredDefaultDoesNotChangeOtherSessions()
    {
        // Arrange
        var customDuration = TimeSpan.FromSeconds(9);
        await using var custom = new ToastTimingFixture(1, customDuration);
        await using var standard = new ToastTimingFixture(1);

        // Act
        _ = custom.Session.Toasts.ShowAsync("custom");
        _ = standard.Session.Toasts.ShowAsync("standard");
        Dispatcher.UIThread.RunJobs();

        // Assert
        custom.Clock.Timers.Should().ContainSingle().Which.Delay.Should().Be(customDuration);
        standard.Clock.Timers.Should().ContainSingle().Which.Delay.Should().Be(TimeSpan.FromSeconds(4));
    }

    [AvaloniaTheory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(2147483648)]
    public void Session_InvalidDefaultDurationFailsDuringConfiguration(long milliseconds)
    {
        // Arrange
        var duration = TimeSpan.FromMilliseconds(milliseconds);

        // Act
        Action configure = () => _ = new AppShellSession { DefaultToastDuration = duration };

        // Assert
        configure.Should().Throw<ArgumentOutOfRangeException>();
    }

    [AvaloniaFact]
    public async Task TextToast_ExplicitDurationOverridesSessionDefault()
    {
        // Arrange
        await using var fixture = new ToastTimingFixture(1, TimeSpan.FromSeconds(9));
        var duration = TimeSpan.FromSeconds(2);

        // Act
        _ = fixture.Session.Toasts.ShowAsync("message", duration: duration);
        Dispatcher.UIThread.RunJobs();

        // Assert
        fixture.Clock.Timers.Should().ContainSingle().Which.Delay.Should().Be(duration);
    }

    [AvaloniaFact]
    public async Task InteractiveToast_WithoutDurationDoesNotStartDefaultTimer()
    {
        // Arrange
        await using var fixture = new ToastTimingFixture(1, TimeSpan.FromSeconds(9));

        // Act
        var toast = fixture.Session.Toasts.ShowAsync<string, bool>("input", static context => context.Input);
        Dispatcher.UIThread.RunJobs();

        // Assert
        fixture.Host.Toasts.Should().ContainSingle().Which.Content.Should().Be("input");
        fixture.Clock.Timers.Should().BeEmpty();
        toast.IsCompleted.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task ReplacingToast_RestartsTimeoutUsingSessionClock()
    {
        var clock = new ManualClock();
        await using var session = new AppShellSession(clock);
        var host = new AppShellOverlayHost { Session = session };
        var window = new Window { Width = 480, Height = 400, Content = host };
        window.Styles.Add(new ShellTheme());
        window.Show();
        try
        {
            var key = new ToastKey("export");
            var duration = TimeSpan.FromSeconds(4);
            var original = session.Toasts.ShowAsync(key, "25%", duration);
            Dispatcher.UIThread.RunJobs();
            var originalTimer = Assert.Single(clock.Timers);
            Assert.Equal(duration, originalTimer.Delay);

            var replacement = session.Toasts.ShowAsync(key, "50%", duration);
            Assert.Equal(OverlayDismissal.Replaced, await original.WaitAsync(TimeSpan.FromSeconds(5)));
            var replacementTimer = Assert.Single(clock.Timers.Skip(1));
            Assert.Equal(duration, replacementTimer.Delay);
            Assert.True(originalTimer.IsDisposed);
            Assert.False(replacement.IsCompleted);
            Assert.Equal("50%", Assert.Single(host.Toasts).Content);

            originalTimer.InvokeCallback();
            Assert.False(replacement.IsCompleted);

            replacementTimer.InvokeCallback();
            Assert.Equal(OverlayDismissal.TimedOut, await replacement.WaitAsync(TimeSpan.FromSeconds(5)));
            Assert.Empty(host.Toasts);
            Assert.True(replacementTimer.IsDisposed);
        }
        finally
        {
            window.Close();
        }
    }
}

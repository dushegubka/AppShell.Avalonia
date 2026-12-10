namespace AppShell.Avalonia.Tests.Overlays;

using AwesomeAssertions;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Themes.Fluent;
using global::Avalonia.Threading;
using global::AppShell.Avalonia.Navigation;
using global::AppShell.Avalonia.Overlays;

public sealed class ToastTimingTests
{
    [AvaloniaFact]
    public async Task ReplacingToast_RestartsTimeoutUsingSessionClock()
    {
        var clock = new ManualClock();
        await using var session = new AppShellSession(clock);
        var host = new AppShellOverlayHost { Session = session };
        var window = new Window { Width = 480, Height = 400, Content = host };
        window.Styles.Add(new FluentTheme());
        window.Show();
        try
        {
            var key = new ToastKey("export");
            var duration = TimeSpan.FromSeconds(4);
            var original = session.Toasts.Show(key, "25%", duration);
            Dispatcher.UIThread.RunJobs();
            var originalTimer = Assert.Single(clock.Timers);
            Assert.Equal(duration, originalTimer.Delay);

            var replacement = session.Toasts.Show(key, "50%", duration);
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

    [AvaloniaFact]
    public async Task MaximumVisibleToasts_QueuesAllPlacementsAndStartsEachTimerOnShow()
    {
        // Arrange
        await using var fixture = new Fixture(1);
        var duration = TimeSpan.FromSeconds(4);
        var first = fixture.Session.Toasts.Show("first", duration);
        var second = fixture.Session.Toasts.ShowAt("second", new Point(24, 64), duration);
        var third = fixture.Session.Toasts.Show("third", duration);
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
        await using var fixture = new Fixture(1);
        var key = new ToastKey("export");
        _ = fixture.Session.Toasts.Show("active");
        var old = fixture.Session.Toasts.Show(key, "old");
        _ = fixture.Session.Toasts.Show("later");
        Dispatcher.UIThread.RunJobs();

        // Act
        var replacement = fixture.Session.Toasts.ShowAt(key, "replacement", new Point(20, 40));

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
        await using var fixture = new Fixture(2);
        var duration = TimeSpan.FromSeconds(10);
        _ = fixture.Session.Toasts.Show("first", duration);
        var second = fixture.Session.Toasts.Show("second", duration);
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
        await using var fixture = new Fixture(1);
        using var cancellation = new CancellationTokenSource();
        var active = fixture.Session.Toasts.Show("active");
        var cancelled = fixture.Session.Toasts.Show("cancelled", cancellationToken: cancellation.Token);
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
        (await queued.WaitAsync(TimeSpan.FromSeconds(5))).Should().Be(new OverlayResult<string>.Closed(OverlayDismissal.HostClosed));
        fixture.Host.Toasts.Should().BeEmpty();
        fixture.Clock.Timers.Should().ContainSingle();
    }

    [AvaloniaFact]
    public async Task ReducingLimit_AfterVisibleTimeExpired_CompletesQueuedTimer()
    {
        // Arrange
        await using var fixture = new Fixture(1);
        var duration = TimeSpan.FromSeconds(4);
        var toast = fixture.Session.Toasts.Show("expired", duration);
        Dispatcher.UIThread.RunJobs();
        fixture.Clock.Advance(duration);
        fixture.Clock.Timers[0].InvokeCallback();

        // Act
        fixture.Host.MaxVisibleToasts = 0;

        // Assert
        (await toast.WaitAsync(TimeSpan.FromSeconds(5))).Should().Be(OverlayDismissal.TimedOut);
        fixture.Host.Toasts.Should().BeEmpty();
    }

    private sealed class Fixture : IAsyncDisposable
    {
        public Fixture(int limit)
        {
            Session = new AppShellSession(Clock);
            Host = new AppShellOverlayHost { Session = Session, MaxVisibleToasts = limit };
            Window = new Window { Width = 480, Height = 400, Content = Host };
            Window.Styles.Add(new FluentTheme());
            Window.Show();
        }

        public ManualClock Clock { get; } = new();
        public AppShellSession Session { get; }
        public AppShellOverlayHost Host { get; }
        public Window Window { get; }

        public async ValueTask DisposeAsync()
        {
            if (Window.IsVisible)
            {
                Window.Close();
            }

            await Session.DisposeAsync();
        }
    }

    private sealed class ManualClock : TimeProvider
    {
        private long _timestamp;

        public List<ManualTimer> Timers { get; } = [];
        public override long TimestampFrequency => TimeSpan.TicksPerSecond;

        public override long GetTimestamp() => _timestamp;

        public void Advance(TimeSpan elapsed) => _timestamp += elapsed.Ticks;

        public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
        {
            var timer = new ManualTimer(callback, state, dueTime);
            Timers.Add(timer);
            return timer;
        }
    }

    private sealed class ManualTimer : ITimer
    {
        private readonly TimerCallback _callback;
        private readonly object? _state;

        public ManualTimer(TimerCallback callback, object? state, TimeSpan delay)
        {
            _callback = callback;
            _state = state;
            Delay = delay;
        }

        public TimeSpan Delay { get; private set; }
        public bool IsDisposed { get; private set; }

        public bool Change(TimeSpan dueTime, TimeSpan period)
        {
            Delay = dueTime;
            return !IsDisposed;
        }

        public void InvokeCallback() => _callback(_state);

        public void Dispose() => IsDisposed = true;

        public ValueTask DisposeAsync()
        {
            Dispose();
            return ValueTask.CompletedTask;
        }
    }
}

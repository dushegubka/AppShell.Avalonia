namespace AppShell.Avalonia.Tests.Overlays;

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

    private sealed class ManualClock : TimeProvider
    {
        public List<ManualTimer> Timers { get; } = [];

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

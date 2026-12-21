namespace AppShell.Avalonia.Overlays.Toasts;

using global::Avalonia.Threading;

/// <summary>Counts only the time a toast spends in the visible stack.</summary>
internal sealed class ToastLifetime : IDisposable
{
    private readonly TimeProvider _clock;
    private readonly Action _expire;
    private TimeSpan _remaining;
    private bool _usePolicyDefault;
    private long _shownAt;
    private ITimer? _timer;
    private object? _timerRun;
    private bool _visible;
    private bool _hovered;
    private bool _disposed;
    private int _revision;

    public ToastLifetime(TimeProvider clock, TimeSpan duration, bool usePolicyDefault, Action expire)
    {
        _clock = clock;
        _remaining = duration;
        _usePolicyDefault = usePolicyDefault;
        _expire = expire;
    }

    public static bool IsValidDuration(TimeSpan duration) =>
        duration > TimeSpan.Zero && duration.TotalMilliseconds <= int.MaxValue;

    public void Show(TimeSpan? policyDefaultDuration)
    {
        if (_usePolicyDefault)
        {
            _remaining = policyDefaultDuration ?? _remaining;
            _usePolicyDefault = false;
        }

        _visible = true;
        StartTimer();
    }

    public void Hide()
    {
        _visible = false;
        _hovered = false;
        Pause();
    }

    public void SetHovered(bool hovered)
    {
        if (_hovered == hovered)
        {
            return;
        }

        _hovered = hovered;
        if (hovered)
        {
            Pause();
        }
        else
        {
            StartTimer();
        }
    }

    private void StartTimer()
    {
        if (!_visible || _hovered || _disposed || _timer is not null || _remaining == TimeSpan.Zero)
        {
            return;
        }

        _shownAt = _clock.GetTimestamp();
        _timerRun = new object();
        _timer = _clock.CreateTimer(OnElapsed, _timerRun, _remaining, Timeout.InfiniteTimeSpan);
    }

    private void Pause()
    {
        if (_timer is null)
        {
            return;
        }

        var elapsed = _clock.GetElapsedTime(_shownAt);
        _remaining = elapsed >= _remaining ? TimeSpan.Zero : _remaining - elapsed;
        StopTimer();
        if (_remaining == TimeSpan.Zero)
        {
            // The old timer callback may still be queued. Expiration takes effect
            // even if the toast is waiting for a visible slot by then.
            var revision = _revision;
            Dispatcher.UIThread.Post(() =>
            {
                if (!_disposed && revision == _revision)
                {
                    _expire();
                }
            });
        }
    }

    public void Reset(TimeSpan duration)
    {
        if (_disposed)
        {
            return;
        }

        _revision++;
        StopTimer();
        _remaining = duration;
        _usePolicyDefault = false;
        StartTimer();
    }

    public void Dispose()
    {
        _disposed = true;
        StopTimer();
    }

    private void StopTimer()
    {
        var timer = _timer;
        _timer = null;
        _timerRun = null;
        timer?.Dispose();
    }

    private void OnElapsed(object? timerRun)
    {
        Dispatcher.UIThread.Post(() =>
        {
            if (ReferenceEquals(_timerRun, timerRun))
            {
                _expire();
            }
        });
    }
}

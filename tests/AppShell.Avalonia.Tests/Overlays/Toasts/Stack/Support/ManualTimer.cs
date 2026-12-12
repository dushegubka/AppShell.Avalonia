namespace AppShell.Avalonia.Tests.Overlays.Toasts.Stack.Support;

internal sealed class ManualTimer : ITimer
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

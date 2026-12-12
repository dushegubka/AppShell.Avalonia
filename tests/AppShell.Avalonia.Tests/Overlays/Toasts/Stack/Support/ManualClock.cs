namespace AppShell.Avalonia.Tests.Overlays.Toasts.Stack.Support;

internal sealed class ManualClock : TimeProvider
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

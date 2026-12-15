namespace AppShell.Avalonia.Meridian.Tests.Traffic;

internal sealed class TestClock : TimeProvider
{
    private long _stamp;
    public override long TimestampFrequency => TimeSpan.TicksPerSecond;
    public override long GetTimestamp() => _stamp;
    public void Advance(TimeSpan span) => _stamp += span.Ticks;
}

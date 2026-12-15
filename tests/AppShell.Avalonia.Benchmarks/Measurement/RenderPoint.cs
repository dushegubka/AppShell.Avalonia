namespace AppShell.Avalonia.Benchmarks.Measurement;

using global::AppShell.Avalonia.Benchmarks.Navigation;

internal struct RenderPoint
{
    public long Timestamp { get; private set; }
    public long Bytes { get; private set; }
    public int Gen0 { get; private set; }

    public void Capture(Operation operation, bool apiCompleted, long timestamp, long bytes, int gen0)
    {
        if (Timestamp != 0 || !apiCompleted && operation is Operation.Reject or Operation.DeferredReject)
        {
            return;
        }

        Timestamp = timestamp;
        Bytes = bytes;
        Gen0 = gen0;
    }
}

namespace AppShell.Avalonia.Benchmarks.Measurement;

using global::AppShell.Avalonia.Benchmarks.Navigation;

internal sealed record Batch(int Round, int Position, Mode Mode, int Warmups, int Cycles)
{
    private static readonly Operation[] _cycle =
    [
        Operation.Push, Operation.Back, Operation.SelectSecond, Operation.SelectFirst,
        Operation.Reject, Operation.DeferredReject
    ];

    public int SampleCount => Cycles * _cycle.Length;
    public int WarmupCount => Warmups * _cycle.Length;
    public Operation OperationAt(int index) => _cycle[index % _cycle.Length];
}

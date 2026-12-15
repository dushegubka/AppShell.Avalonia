namespace AppShell.Avalonia.Benchmarks.Measurement;

using global::AppShell.Avalonia.Benchmarks.Navigation;

internal static class RunPlan
{
    private const int WarmupCycles = 3;
    private const int MeasuredCycles = 8;

    public static IReadOnlyList<Batch> Create(bool separateWindow, bool smoke)
    {
        var modes = Enum.GetValues<Mode>()
            .Where(mode => separateWindow || mode is not (Mode.OtherWindow or Mode.OtherWindowIdle))
            .ToArray();
        var rounds = smoke ? 1 : modes.Length;
        var batches = new List<Batch>(rounds * modes.Length);
        for (var round = 0; round < rounds; round++)
        {
            for (var position = 0; position < modes.Length; position++)
            {
                var mode = modes[(round + position) % modes.Length];
                batches.Add(new Batch(round, position, mode, smoke ? 1 : WarmupCycles, smoke ? 1 : MeasuredCycles));
            }
        }

        return batches;
    }
}

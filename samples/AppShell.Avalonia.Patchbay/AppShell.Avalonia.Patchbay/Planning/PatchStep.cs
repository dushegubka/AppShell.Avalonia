namespace AppShell.Avalonia.Patchbay.Planning;

public sealed class PatchStep
{
    public PatchStep(Fiber? before, Fiber? after)
    {
        Before = before;
        After = after;
    }

    public Fiber? Before { get; }
    public Fiber? After { get; }

    internal void Apply(List<Fiber> target)
    {
        if (Before is not null)
        {
            target.Remove(Before);
        }

        if (After is not null)
        {
            target.Add(After);
        }
    }
}

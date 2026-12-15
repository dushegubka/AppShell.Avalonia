namespace AppShell.Avalonia.Meridian.Planning;

using global::AppShell.Avalonia.Meridian.Traffic;

public sealed class Proposal
{
    internal Proposal(Schedule source, IReadOnlyList<Flight> conflicts, Revision[] revisions)
    {
        Source = source;
        Conflicts = conflicts;
        Changes = Array.AsReadOnly(revisions);
    }

    internal Schedule Source { get; }
    public IReadOnlyList<Flight> Conflicts { get; }
    public IReadOnlyList<Revision> Changes { get; }
    public bool CanApply => Changes.Count > 0;
    public int Count => Changes.Count;
}

namespace AppShell.Avalonia.Patchbay.Planning;

using global::AppShell.Avalonia.Patchbay.Inventory;

public sealed class LooseEnd
{
    public LooseEnd(PortId source, Jacket jacket, Fiber? original)
    {
        Source = source;
        Jacket = jacket;
        Original = original;
    }

    public PortId Source { get; }
    public Jacket Jacket { get; }
    public Fiber? Original { get; }

    public bool Holds(PortId port) => Source == port || Original?.Contains(port) == true;
}

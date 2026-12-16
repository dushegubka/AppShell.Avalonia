namespace AppShell.Avalonia.Patchbay.Controls;

using global::AppShell.Avalonia.Patchbay.Inventory;

internal sealed class PortDrag
{
    public PortDrag(PortId source, int version)
    {
        Source = source;
        Version = version;
    }

    public PortId Source { get; }
    public int Version { get; }
}

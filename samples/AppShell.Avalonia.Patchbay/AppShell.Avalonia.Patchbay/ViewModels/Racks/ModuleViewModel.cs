namespace AppShell.Avalonia.Patchbay.ViewModels.Racks;

using global::AppShell.Avalonia.Patchbay.Inventory;

public sealed class ModuleViewModel
{
    private const string Sfp = "10G  /  SFP+";
    private const string Cassette = "OS2  /  LC";
    private const string Uplink = "40G  /  QSFP";

    public ModuleViewModel(RackPaneViewModel owner, int slot)
    {
        Owner = owner;
        Slot = slot;
        Ports = Enumerable.Range(1, InventoryMap.Ports)
            .Select(i => new PortViewModel(owner, new PortId(owner.Rack.Index, slot, i, owner.Rear))).ToArray();
        Type = slot % 2 == 1 ? Cassette : owner.Rear ? Uplink : Sfp;
    }

    public RackPaneViewModel Owner { get; }
    public int Slot { get; }
    public string Name => Ports[0].Id.Card;
    public string Unit => Ports[0].Id.Unit;
    public string Type { get; }
    public IReadOnlyList<PortViewModel> Ports { get; }
}

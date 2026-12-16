namespace AppShell.Avalonia.Patchbay.Inventory;

public readonly record struct PortId
{
    private const string CodeFormat = "{0} · {1}/{2:00}";
    private const string RearFormat = "{0} · тыл";

    public PortId(int rack, int slot, int number, bool rear = false)
    {
        Rack = rack;
        Slot = slot;
        Number = number;
        Rear = rear;
    }

    public int Rack { get; }
    public int Slot { get; }
    public int Number { get; }
    public bool Rear { get; }

    public bool IsValid => (uint)Rack < InventoryMap.Racks.Count && Slot is >= 0 and < InventoryMap.Banks
                                                                 && Number is >= 1 and <= InventoryMap.Ports;

    public string RackName => InventoryMap.Racks[Rack].Name;
    public string Unit => InventoryMap.Units[Slot];
    public string Card => Rear ? InventoryMap.RearCards[Slot] : InventoryMap.Cards[Slot];

    public override string ToString()
    {
        var address = string.Format(CodeFormat, RackName, Unit, Number);
        return Rear ? string.Format(RearFormat, address) : address;
    }
}

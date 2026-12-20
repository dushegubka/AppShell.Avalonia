namespace AppShell.Avalonia.Inventory.Domain;

public readonly record struct Position
{
    public int OnHand { get; init; }
    public int Reserved { get; init; }
    public int Expected { get; init; }
    public int Available => OnHand - Reserved;
}

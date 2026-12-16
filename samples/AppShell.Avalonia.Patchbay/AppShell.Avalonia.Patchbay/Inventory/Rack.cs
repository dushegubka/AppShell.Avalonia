namespace AppShell.Avalonia.Patchbay.Inventory;

public sealed class Rack
{
    public Rack(int index, string name, string hall, int level, string purpose)
    {
        Index = index;
        Name = name;
        Hall = hall;
        Level = level;
        Purpose = purpose;
    }

    public int Index { get; }
    public string Name { get; }
    public string Hall { get; }
    public int Level { get; }
    public string Purpose { get; }
}

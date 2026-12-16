namespace AppShell.Avalonia.Patchbay.Planning;

using global::AppShell.Avalonia.Patchbay.Inventory;

public sealed record Fiber
{
    private const string LabelFormat = "FO-{0:0000}";

    public Fiber(int id, PortId a, PortId b, Jacket jacket)
    {
        Id = id;
        A = a;
        B = b;
        Jacket = jacket;
    }

    public int Id { get; }
    public PortId A { get; }
    public PortId B { get; }
    public Jacket Jacket { get; }
    public string Label => string.Format(LabelFormat, Id);
    public bool Contains(PortId port) => port == A || port == B;
    public PortId Other(PortId port) => A == port ? B : A;
}

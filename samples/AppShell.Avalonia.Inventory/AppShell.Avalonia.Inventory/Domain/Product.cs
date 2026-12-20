namespace AppShell.Avalonia.Inventory.Domain;

public sealed record Product
{
    public int Id { get; init; }
    public required string Name { get; init; }
    public required string Sku { get; init; }
    public Category Category { get; init; }
    public decimal Cost { get; init; }
    public decimal Price { get; init; }
    public int Minimum { get; init; }
}

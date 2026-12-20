namespace AppShell.Avalonia.Inventory.Domain;

using System.Text.Json.Serialization;

public sealed record StockLine
{
    public int ProductId { get; init; }
    public int Quantity { get; init; }
    public decimal Price { get; init; }
    public decimal Cost { get; init; }
    public int Delta { get; init; }

    [JsonIgnore] public decimal Total => Quantity * Price;
}

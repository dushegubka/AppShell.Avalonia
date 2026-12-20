namespace AppShell.Avalonia.Inventory.Domain;

using System.Text.Json.Serialization;

public sealed record Document
{
    public int Id { get; init; }
    public int? OriginId { get; init; }
    public DateOnly Date { get; init; }
    public Operation Kind { get; init; }
    public DocumentState State { get; init; }
    public Warehouse Warehouse { get; init; }
    public Warehouse? Destination { get; init; }
    public string Party { get; init; } = string.Empty;
    public string Note { get; init; } = string.Empty;
    public required StockLine[] Lines { get; init; }

    [JsonIgnore] public decimal Total => Lines.Sum(line => line.Total);

    public bool Involves(Warehouse warehouse) => Warehouse == warehouse || Destination == warehouse;
}

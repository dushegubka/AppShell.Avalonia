namespace AppShell.Avalonia.Inventory.Domain;

using System.Text.Json.Serialization;

public sealed record StockData
{
    [JsonRequired] public Guid Revision { get; init; } = Guid.NewGuid();
    public required Product[] Products { get; init; }
    [JsonRequired] public Document[] Documents { get; init; } = [];
}

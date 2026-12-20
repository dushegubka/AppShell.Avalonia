namespace AppShell.Avalonia.Inventory.Storage;

using System.Text.Json.Serialization;
using Domain;

[JsonSourceGenerationOptions(RespectNullableAnnotations = true)]
[JsonSerializable(typeof(StockData))]
internal partial class StockJson : JsonSerializerContext
{
}

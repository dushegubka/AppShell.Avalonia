using System.Text.Json.Serialization;

namespace AppShell.Avalonia.SampleApp.Catalog;

[JsonSourceGenerationOptions(UseStringEnumConverter = true)]
[JsonSerializable(typeof(Recipe[]))]
internal partial class HandbookJson : JsonSerializerContext
{
}

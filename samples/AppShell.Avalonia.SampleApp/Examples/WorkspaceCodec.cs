namespace AppShell.Avalonia.SampleApp.Examples;

using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using global::AppShell.Avalonia.Navigation.State;

/// <summary>Application-owned JSON representation. Only registered contracts are accepted, including under AOT.</summary>
internal sealed class WorkspaceCodec : IStateCodec<JsonElement>
{
    public JsonElement Encode<T>(T value) => JsonSerializer.SerializeToElement(value, Metadata<T>());

    public T Decode<T>(JsonElement data) => data.Deserialize(Metadata<T>()) ?? throw new JsonException();

    private static JsonTypeInfo<T> Metadata<T>() =>
        WorkspaceJson.Default.GetTypeInfo(typeof(T)) as JsonTypeInfo<T> ?? throw new NotSupportedException();
}

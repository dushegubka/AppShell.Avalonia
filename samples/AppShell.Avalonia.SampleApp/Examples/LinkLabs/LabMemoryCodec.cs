namespace AppShell.Avalonia.SampleApp.Examples.LinkLabs;

using global::AppShell.Avalonia.Navigation.State;

internal sealed class LabMemoryCodec : IStateCodec<object?>
{
    public object? Encode<T>(T value) => value;

    public T Decode<T>(object? data) => (T)data!;
}

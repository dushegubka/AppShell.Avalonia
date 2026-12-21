namespace AppShell.Avalonia.Navigation.State;

internal sealed class PagePersistence
{
    internal PagePersistence(string key, int version, IModelState? model = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(version);
        Key = key;
        Version = version;
        Model = model;
    }

    internal string Key { get; }
    internal int Version { get; }
    internal IModelState? Model { get; }
}

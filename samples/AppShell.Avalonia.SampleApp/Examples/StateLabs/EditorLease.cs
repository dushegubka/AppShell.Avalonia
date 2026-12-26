namespace AppShell.Avalonia.SampleApp.Examples.StateLabs;

internal sealed class EditorLease : IDisposable
{
    internal string Id { get; } = Guid.NewGuid().ToString("N")[..6];
    internal bool Released { get; private set; }

    public void Dispose() => Released = true;
}

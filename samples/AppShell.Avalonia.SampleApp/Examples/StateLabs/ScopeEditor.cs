namespace AppShell.Avalonia.SampleApp.Examples.StateLabs;

internal sealed class ScopeEditor
{
    public ScopeEditor(EditorLease lease)
    {
        Lease = lease;
    }

    internal EditorLease Lease { get; }
}

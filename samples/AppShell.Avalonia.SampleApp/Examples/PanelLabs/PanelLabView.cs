namespace AppShell.Avalonia.SampleApp.Examples.PanelLabs;

using global::Avalonia.Controls;
using Navigation.Session;

internal sealed class PanelLabView : Border, IAsyncDisposable
{
    private readonly AppShellSession _session;

    public PanelLabView(AppShellSession session)
    {
        _session = session;
    }

    public ValueTask DisposeAsync() => _session.DisposeAsync();
}

namespace AppShell.Avalonia.SampleApp.Examples.ModalLabs;

using global::Avalonia.Controls;
using global::AppShell.Avalonia.Navigation.Session;

internal sealed class ModalLabView : Border, IAsyncDisposable
{
    private readonly AppShellSession _session;

    public ModalLabView(AppShellSession session)
    {
        _session = session;
    }

    public ValueTask DisposeAsync() => _session.DisposeAsync();
}

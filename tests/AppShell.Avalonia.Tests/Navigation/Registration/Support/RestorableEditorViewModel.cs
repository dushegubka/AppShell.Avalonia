namespace AppShell.Avalonia.Tests.Navigation.Registration.Support;

using global::AppShell.Avalonia.Navigation.State;

internal sealed class RestorableEditorViewModel : IRestorable<string>, IDisposable
{
    public string Draft { get; set; } = string.Empty;
    public bool IsDisposed { get; private set; }

    public string Capture() => Draft;

    public void Restore(string state) => Draft = state;

    public void Dispose() => IsDisposed = true;
}

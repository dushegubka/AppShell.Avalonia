namespace AppShell.Avalonia.Tests.Navigation.ViewModels.Support;

using global::Avalonia.Controls;

internal sealed class SharedEditorPage : ContentPage, IDisposable
{
    public SharedEditorPage(SharedEditorViewModel editor)
    {
        DataContext = editor;
    }

    public bool IsDisposed { get; private set; }

    public void Dispose() => IsDisposed = true;
}

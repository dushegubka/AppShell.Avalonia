namespace AppShell.Avalonia.Tests.Navigation.ViewModels.Support;

using global::Avalonia.Controls;

internal sealed class EditorPage : ContentPage, IAsyncDisposable
{
    public EditorPage(EditorViewModel editor)
    {
        DataContext = editor;
    }

    public bool IsDisposed { get; private set; }

    public ValueTask DisposeAsync()
    {
        IsDisposed = true;
        return ValueTask.CompletedTask;
    }
}

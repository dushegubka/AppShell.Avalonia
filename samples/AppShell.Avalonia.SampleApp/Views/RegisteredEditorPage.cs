namespace AppShell.Avalonia.SampleApp.Views;

using global::Avalonia.Controls;
using global::AppShell.Avalonia.Navigation.Registration;
using global::AppShell.Avalonia.SampleApp.ViewModels.Documents;

[AppShellPage<DocumentEditor>(RestoreKey = "documents.editor")]
internal sealed class RegisteredEditorPage : ContentPage, IAsyncDisposable
{
    private const string EditorTitle = "Editor from DI";

    public RegisteredEditorPage(DocumentEditor editor)
    {
        Header = EditorTitle;
        DataContext = editor;
        Content = editor;
    }

    public bool IsDisposed { get; private set; }

    public ValueTask DisposeAsync()
    {
        IsDisposed = true;
        return ValueTask.CompletedTask;
    }
}

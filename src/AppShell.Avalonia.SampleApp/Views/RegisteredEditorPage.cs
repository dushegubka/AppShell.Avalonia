namespace AppShell.Avalonia.SampleApp.Views;

using global::Avalonia.Controls;
using global::AppShell.Avalonia.SampleApp.ViewModels;

internal sealed class RegisteredEditorPage : ContentPage
{
    private const string EditorTitle = "Editor from DI";

    public RegisteredEditorPage(DocumentEditor editor)
    {
        Header = EditorTitle;
        DataContext = editor;
        Content = editor;
    }
}

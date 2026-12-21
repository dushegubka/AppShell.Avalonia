namespace AppShell.Avalonia.Tests.Navigation.Registration.Support;

using global::AppShell.Avalonia.Navigation.Registration;
using global::Avalonia.Controls;

[AppShellPage<RestorableEditor>(RestoreKey = "editor")]
internal sealed class RestorableEditorPage : ContentPage
{
    public RestorableEditorPage(RestorableEditor model)
    {
        DataContext = model;
    }
}

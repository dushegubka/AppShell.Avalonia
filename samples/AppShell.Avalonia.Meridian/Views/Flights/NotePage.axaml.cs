namespace AppShell.Avalonia.Meridian.Views.Flights;

using global::Avalonia.Controls;
using global::AppShell.Avalonia.Navigation.Registration;
using global::AppShell.Avalonia.Meridian.ViewModels.Flights;

[AppShellPage<NoteViewModel>]
public sealed partial class NotePage : ContentPage
{
    public NotePage()
    {
        InitializeComponent();
    }
}

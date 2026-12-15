namespace AppShell.Avalonia.Meridian.Views.Inspector;

using global::Avalonia.Controls;
using global::AppShell.Avalonia.Navigation.Registration;
using global::AppShell.Avalonia.Meridian.ViewModels.Inspector;

[AppShellPage<CrewViewModel>]
public sealed partial class CrewPage : ContentPage
{
    public CrewPage()
    {
        InitializeComponent();
    }
}

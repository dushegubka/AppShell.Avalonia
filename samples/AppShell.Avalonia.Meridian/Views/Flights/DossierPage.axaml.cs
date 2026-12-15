namespace AppShell.Avalonia.Meridian.Views.Flights;

using global::Avalonia.Controls;
using global::AppShell.Avalonia.Navigation.Registration;
using global::AppShell.Avalonia.Meridian.ViewModels.Flights;
using global::AppShell.Avalonia.Navigation.DeepLinks;

[AppShellPage<DossierViewModel>]
[DeepLink("meridian://flights/{id:int}")]
public sealed partial class DossierPage : ContentPage
{
    public DossierPage()
    {
        InitializeComponent();
    }
}

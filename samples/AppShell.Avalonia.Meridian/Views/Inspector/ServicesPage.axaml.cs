namespace AppShell.Avalonia.Meridian.Views.Inspector;

using global::Avalonia.Controls;
using global::AppShell.Avalonia.Navigation.Registration;
using global::AppShell.Avalonia.Meridian.ViewModels.Inspector;

[AppShellPage<ServicesViewModel>]
public sealed partial class ServicesPage : ContentPage
{
    public ServicesPage()
    {
        InitializeComponent();
    }
}

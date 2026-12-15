namespace AppShell.Avalonia.Meridian.Views.Inspector;

using global::Avalonia.Controls;
using global::AppShell.Avalonia.Navigation.Registration;
using global::AppShell.Avalonia.Meridian.ViewModels.Inspector;

[AppShellPage<BaggageViewModel>]
public sealed partial class BaggagePage : ContentPage
{
    public BaggagePage()
    {
        InitializeComponent();
    }
}

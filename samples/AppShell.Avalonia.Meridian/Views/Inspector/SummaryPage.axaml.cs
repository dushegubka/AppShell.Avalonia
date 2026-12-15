namespace AppShell.Avalonia.Meridian.Views.Inspector;

using global::Avalonia.Controls;
using global::AppShell.Avalonia.Navigation.Registration;
using global::AppShell.Avalonia.Meridian.ViewModels.Inspector;

[AppShellPage<SummaryViewModel>]
public sealed partial class SummaryPage : ContentPage
{
    public SummaryPage()
    {
        InitializeComponent();
    }
}

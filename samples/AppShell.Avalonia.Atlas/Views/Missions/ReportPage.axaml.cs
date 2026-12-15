namespace AppShell.Avalonia.Atlas.Views.Missions;

using global::Avalonia.Controls;
using global::AppShell.Avalonia.Navigation.Registration;
using global::AppShell.Avalonia.Atlas.ViewModels.Missions;

[AppShellPage<ReportViewModel>]
public sealed partial class ReportPage : ContentPage
{
    public ReportPage()
    {
        InitializeComponent();
    }
}

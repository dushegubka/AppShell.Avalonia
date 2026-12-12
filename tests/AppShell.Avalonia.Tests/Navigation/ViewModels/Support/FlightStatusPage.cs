namespace AppShell.Avalonia.Tests.Navigation.ViewModels.Support;

using global::AppShell.Avalonia.Navigation;
using global::Avalonia.Controls;

[AppShellPage<FlightStatusViewModel>]
internal sealed class FlightStatusPage : ContentPage
{
    public FlightStatusPage(FlightStatusViewModel model)
    {
        DataContext = model;
    }
}

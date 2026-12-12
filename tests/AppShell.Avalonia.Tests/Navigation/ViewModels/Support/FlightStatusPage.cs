namespace AppShell.Avalonia.Tests.Navigation.ViewModels.Support;

using global::Avalonia.Controls;
using global::AppShell.Avalonia.Navigation.Registration;

[AppShellPage<FlightStatusViewModel>]
internal sealed class FlightStatusPage : ContentPage
{
    public FlightStatusPage(FlightStatusViewModel model)
    {
        DataContext = model;
    }
}

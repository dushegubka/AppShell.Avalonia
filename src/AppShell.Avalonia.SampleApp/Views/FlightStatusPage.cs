namespace AppShell.Avalonia.SampleApp.Views;

using global::AppShell.Avalonia.Navigation;
using global::AppShell.Avalonia.SampleApp.ViewModels;
using global::Avalonia;
using global::Avalonia.Controls;

[AppShellPage<FlightStatusViewModel>]
internal sealed class FlightStatusPage : ContentPage
{
    private const string PageTitle = "Flight status";

    public FlightStatusPage(FlightStatusViewModel model)
    {
        DataContext = model;
        Header = PageTitle;
        Content = new TextBlock { Text = model.Flight.Value, FontSize = 26, Margin = new Thickness(24) };
    }
}

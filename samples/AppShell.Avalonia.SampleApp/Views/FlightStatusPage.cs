namespace AppShell.Avalonia.SampleApp.Views;

using global::Avalonia.Controls;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Navigation.Registration;
using global::AppShell.Avalonia.SampleApp.ViewModels.Travel;

[AppShellPage<FlightStatusViewModel>]
internal sealed class FlightStatusPage : ContentPage
{
    private const string PageTitle = "Flight status";
    private const string AddConnection = "Add connection";
    private const string SelectionHint = "Select a flight. Back clears the selection first.";

    public FlightStatusPage(FlightStatusViewModel model)
    {
        DataContext = model;
        Header = PageTitle;
        NavigatedTo += (_, _) => model.Visit();
        var flights = new ListBox { ItemsSource = model.Flights, SelectionMode = SelectionMode.Multiple };
        AppShell.SetBackHandler(this, new ClearSelectionCommand(flights));
        var connection = new Button { Content = AddConnection, IsVisible = model.Flights.Count == 0 };
        connection.Click += async (_, _) => await model.AddConnectionAsync();
        var panel = new StackPanel
        {
            Classes = { "page", "form" },
            Children =
            {
                new TextBlock { Text = model.Flight.Value, Classes = { "title" } },
                new TextBlock { Text = SelectionHint, Classes = { "hint" } },
                flights,
                connection
            }
        };
        Content = new ScrollViewer { Content = panel };
    }
}

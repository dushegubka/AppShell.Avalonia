namespace AppShell.Avalonia.SampleApp.Views;

using System.Windows.Input;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Navigation;
using global::AppShell.Avalonia.SampleApp.ViewModels;
using global::Avalonia;
using global::Avalonia.Controls;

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
        AppShell.SetBackHandler(this, new ClearSelection(flights));
        var connection = new Button { Content = AddConnection, IsVisible = model.Flights.Count == 0 };
        connection.Click += async (_, _) => await model.AddConnectionAsync();
        Content = new StackPanel
        {
            Margin = new Thickness(24),
            Spacing = 12,
            Children =
            {
                new TextBlock { Text = model.Flight.Value, FontSize = 26 },
                new TextBlock { Text = SelectionHint },
                flights,
                connection
            }
        };
    }

    private sealed class ClearSelection : ICommand
    {
        private readonly ListBox _list;

        public ClearSelection(ListBox list)
        {
            _list = list;
            list.SelectionChanged += (_, _) => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
        }

        public event EventHandler? CanExecuteChanged;
        public bool CanExecute(object? parameter) => _list.SelectedIndex >= 0;
        public void Execute(object? parameter) => _list.UnselectAll();
    }
}

namespace AppShell.Avalonia.Orbita.Views;

using global::Avalonia.Controls;
using global::Avalonia.Interactivity;

public sealed partial class OverviewPage : UserControl
{
    public OverviewPage()
    {
        InitializeComponent();
    }

    private void SelectVehicle(object? sender, RoutedEventArgs args) => FleetSelector.IsDropDownOpen = true;
}

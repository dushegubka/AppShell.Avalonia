namespace AppShell.Avalonia.Inventory.Views;

using global::Avalonia.Controls;
using global::Avalonia.Interactivity;
using ViewModels;

public sealed partial class MainView : UserControl
{
    public MainView()
    {
        InitializeComponent();
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    private void OnLoaded(object? sender, RoutedEventArgs args)
    {
        if (DataContext is MainViewModel { Ready: false } model)
        {
            model.StartCommand.Execute(null);
        }
    }

    private async void OnUnloaded(object? sender, RoutedEventArgs args)
    {
        if (DataContext is MainViewModel model)
        {
            try
            {
                await model.DisposeAsync();
            }
            catch (OperationCanceledException)
            {
                // Activity teardown also cancels pending requests.
            }
        }
    }
}

namespace AppShell.Avalonia.SampleApp.Views;

using global::Avalonia.Controls;
using global::AppShell.Avalonia.Navigation.Events;
using global::AppShell.Avalonia.SampleApp.ViewModels.Navigation;

public sealed partial class NavigationEventsPanel : UserControl
{
    public NavigationEventsPanel()
    {
        InitializeComponent();
    }

    internal void Display(INavigationEvents? events)
    {
        (DataContext as NavigationEventsViewModel)?.Dispose();
        DataContext = events is null ? null : new NavigationEventsViewModel(events);
        IsVisible = events is not null;
    }
}

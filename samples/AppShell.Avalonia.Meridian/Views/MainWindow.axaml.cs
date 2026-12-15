namespace AppShell.Avalonia.Meridian.Views;

using global::Avalonia.Controls;
using global::Avalonia.Interactivity;
using global::AppShell.Avalonia.Overlays.Toasts.Stack;
using Moves;
using global::Avalonia.Styling;
using global::AppShell.Avalonia.Navigation.Session;
using global::AppShell.Avalonia.Meridian.ViewModels;

public sealed partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
    }

    public MainWindow(AppShellSession session, WorkspaceViewModel workspace) : this()
    {
        Layers.ToastStackPolicy = ToastStackPolicies.OrderBy(
            static items => items.OrderByDescending(Priority).ThenBy(item => item.ArrivalOrder),
            static (incoming, visible) => Priority(incoming) > Priority(visible));
        Shell.Session = session;
        Layers.Session = session;
        DataContext = workspace;
    }

    private static int Priority(ToastStackItem item) => item.Content switch
    {
        ConnectionView => 2,
        _ when item.IsInteractive => 1,
        _ => 0
    };

    private void SwitchTheme(object? sender, RoutedEventArgs args) =>
        RequestedThemeVariant = ActualThemeVariant == ThemeVariant.Dark ? ThemeVariant.Light : ThemeVariant.Dark;
}

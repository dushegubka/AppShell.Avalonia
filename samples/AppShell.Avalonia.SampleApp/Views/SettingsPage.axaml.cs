namespace AppShell.Avalonia.SampleApp.Views;

using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Interactivity;
using global::AppShell.Avalonia.Overlays.Hosting;
using global::AppShell.Avalonia.Overlays.Toasts;
using global::AppShell.Avalonia.Overlays.Toasts.Stack;
using Shell = global::AppShell.Avalonia.Controls.AppShell;

internal sealed partial class SettingsPage : ContentPage
{
    private static readonly IToastStackPolicy _newestInputFirst = ToastStackPolicies.OrderBy(
        static toasts => toasts.OrderByDescending(static toast => toast.IsInteractive)
            .ThenByDescending(static toast => toast.ArrivalOrder),
        static (incoming, visible) => incoming.IsInteractive && !visible.IsInteractive);

    private readonly Shell _shell;
    private readonly AppShellOverlayHost _layers;

    internal SettingsPage(Shell shell, AppShellOverlayHost layers)
    {
        _shell = shell;
        _layers = layers;
        InitializeComponent();
        TabPlacementChoice.SelectedIndex = 0;
        ToastCornerChoice.SelectedIndex = 0;
    }

    private void ChangeTabPlacement(object? sender, SelectionChangedEventArgs args)
    {
        if (sender is ComboBox { SelectedItem: ComboBoxItem { Tag: Dock placement } })
        {
            _shell.TabStripPlacement = placement;
        }
        else
        {
            _shell.ClearValue(TabControl.TabStripPlacementProperty);
        }
    }

    private void ChangeToastCorner(object? sender, SelectionChangedEventArgs args)
    {
        if (sender is ComboBox { SelectedItem: ComboBoxItem { Tag: ToastCorner corner } })
        {
            _layers.ToastCorner = corner;
        }
    }

    private void ChangeToastStackPosition(object? sender, RoutedEventArgs args)
    {
        _layers.ToastStackPosition = sender is CheckBox { IsChecked: true }
            ? new Point(250, 100)
            : null;
    }

    private void ChangeToastLimit(object? sender, RoutedEventArgs args) =>
        _layers.MaxVisibleToasts = sender is CheckBox { IsChecked: true } ? 2 : null;

    private void ChangeInteractiveToastLimit(object? sender, RoutedEventArgs args) =>
        _layers.MaxVisibleInteractiveToasts =
            sender is CheckBox { IsChecked: true } ? 1 : null;

    private void ChangeToastStackPolicy(object? sender, RoutedEventArgs args) =>
        _layers.ToastStackPolicy = sender is CheckBox { IsChecked: true }
            ? _newestInputFirst
            : ToastStackPolicies.InteractiveFirst;
}

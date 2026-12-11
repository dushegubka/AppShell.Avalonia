namespace AppShell.Avalonia.SampleApp.Views;

using global::AppShell.Avalonia.Overlays;
using global::AppShell.Avalonia.SampleApp.ViewModels;
using global::Avalonia.Controls;
using global::Avalonia.Interactivity;
using Microsoft.Extensions.DependencyInjection;

[AppShellOverlay<DeliveryAddressForm>]
public sealed partial class DeliveryAddressView : UserControl
{
    public DeliveryAddressView()
    {
        InitializeComponent();
    }

    [ActivatorUtilitiesConstructor]
    public DeliveryAddressView(DeliveryAddressForm form) : this()
    {
        DataContext = form;
    }

    private void SaveAddress(object? sender, RoutedEventArgs args)
    {
        if (DataContext is DeliveryAddressForm form)
        {
            form.Save();
        }
    }

    private void CancelAddress(object? sender, RoutedEventArgs args)
    {
        if (DataContext is DeliveryAddressForm form)
        {
            form.Cancel();
        }
    }
}

namespace AppShell.Avalonia.SampleApp.Views;

using global::Avalonia.Controls;
using global::AppShell.Avalonia.Navigation.DeepLinks;
using global::Avalonia.Interactivity;
using Microsoft.Extensions.DependencyInjection;
using global::AppShell.Avalonia.Overlays.Registration;
using global::AppShell.Avalonia.SampleApp.ViewModels.Delivery;

[DeepLink("shop://delivery/{address}")]
[AppShellOverlay<DeliveryAddressViewModel>]
public sealed partial class DeliveryAddressView : UserControl
{
    public DeliveryAddressView()
    {
        InitializeComponent();
    }

    [ActivatorUtilitiesConstructor]
    public DeliveryAddressView(DeliveryAddressViewModel form) : this()
    {
        DataContext = form;
    }

    private void SaveAddress(object? sender, RoutedEventArgs args)
    {
        if (DataContext is DeliveryAddressViewModel form)
        {
            form.Save();
        }
    }

    private void CancelAddress(object? sender, RoutedEventArgs args)
    {
        if (DataContext is DeliveryAddressViewModel form)
        {
            form.Cancel();
        }
    }
}

namespace AppShell.Avalonia.SampleApp.Examples.LinkLabs;

using global::Avalonia.Controls;
using global::AppShell.Avalonia.Navigation.DeepLinks;
using global::AppShell.Avalonia.Navigation.Registration;
using static global::AppShell.Avalonia.SampleApp.Localization.Strings;

[AppShellPage<LabOrderViewModel>]
[DeepLink("/orders/{id:int}/{tab?}")]
internal sealed class LabOrderPage : ContentPage
{
    public LabOrderPage(LabOrderViewModel model)
    {
        DataContext = model;
        var order = model.Order;
        Content = LinkLabsFactory.Card(Pick($"Заказ № {order.Id}", $"Order #{order.Id}"),
            order.Tab ?? Pick("Обзор", "Overview"));
    }
}

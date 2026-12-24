namespace AppShell.Avalonia.Tests.Navigation.DeepLinks.Support;

using global::Avalonia.Controls;
using global::AppShell.Avalonia.Navigation.DeepLinks;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Registration;

[AppShellPage<OrderLinkViewModel>]
[DeepLink("/catalog/{store}/{order_id}/{page?}/{tab?}", Name = "catalog",
    DuplicatePolicy = ShellPageDuplicatePolicy.Join)]
[DeepLink("shop://stores/{store:guid}/orders/{order_id:int}/{tab?}", Name = "app")]
[DeepLink("/stores/{store}/orders/{order_id}/{tab?}", Name = "relative")]
internal sealed class OrderLinkPage : ContentPage
{
    public OrderLinkPage(OrderLinkViewModel viewModel)
    {
        DataContext = viewModel;
    }
}

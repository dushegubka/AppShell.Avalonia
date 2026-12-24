namespace AppShell.Avalonia.Tests.Navigation.DeepLinks.Support;

using global::AppShell.Avalonia.Navigation.Pages;


internal sealed class OrderLinkViewModel
{
    public OrderLinkViewModel(PageContext<OrderLink> input)
    {
        Input = input.Input;
    }

    public OrderLink Input { get; }
}

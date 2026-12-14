namespace AppShell.Avalonia.Tests.Navigation.DeepLinks.Support;

using global::AppShell.Avalonia.Navigation.Pages;


internal sealed class OrderLinkModel
{
    public OrderLinkModel(PageContext<OrderLink> input)
    {
        Input = input.Input;
    }

    public OrderLink Input { get; }
}

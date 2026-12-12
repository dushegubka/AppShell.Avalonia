namespace AppShell.Avalonia.Tests.Navigation.DeepLinks.Support;

using global::AppShell.Avalonia.Navigation.Registration;

internal sealed class OrderLinkModel
{
    public OrderLinkModel(ShellPageInput<OrderLink> input)
    {
        Input = input.Value;
    }

    public OrderLink Input { get; }
}

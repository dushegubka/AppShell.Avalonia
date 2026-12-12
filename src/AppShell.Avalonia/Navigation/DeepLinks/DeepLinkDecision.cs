namespace AppShell.Avalonia.Navigation.DeepLinks;

public sealed class DeepLinkDecision
{
    private DeepLinkDecision(Uri? destination = null)
    {
        Destination = destination;
    }

    public static DeepLinkDecision Allow { get; } = new();
    public static DeepLinkDecision Reject { get; } = new();

    public static DeepLinkDecision Redirect(Uri destination) =>
        new(destination ?? throw new ArgumentNullException(nameof(destination)));

    internal Uri? Destination { get; }
}

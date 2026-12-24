namespace AppShell.Avalonia.SampleApp.ViewModels.Delivery;

using global::AppShell.Avalonia.Overlays.Dismissal;
using global::AppShell.Avalonia.Overlays.Results;

public sealed class DeliveryAddressViewModel
{
    private const string DiscardPrompt = "Discard the unsaved delivery address?";
    private readonly OverlayContext<string, string> _context;

    public DeliveryAddressViewModel(OverlayContext<string, string> context)
    {
        _context = context;
        Address = context.Input;
        if (context.Dismissal is { } dismissal)
        {
            dismissal.CanDismissAsync = CanDismissAsync;
        }
    }

    public string? Address { get; set; }

    internal void Save() => _context.Complete(Address ?? string.Empty);

    internal void Cancel() => _context.Cancel();

    private ValueTask<bool> CanDismissAsync(OverlayDismissRequest request) =>
        string.Equals(Address, _context.Input, StringComparison.Ordinal)
            ? ValueTask.FromResult(true)
            : new ValueTask<bool>(request.ConfirmAsync(DiscardPrompt));
}

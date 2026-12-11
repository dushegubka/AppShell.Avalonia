namespace AppShell.Avalonia.SampleApp.ViewModels;

using global::AppShell.Avalonia.Overlays;

public sealed class DeliveryAddressForm
{
    private const string DiscardPrompt = "Discard the unsaved delivery address?";
    private readonly OverlayContext<string, string> _context;

    public DeliveryAddressForm(OverlayContext<string, string> context)
    {
        _context = context;
        Address = context.Input;
        context.CanDismissAsync = CanDismissAsync;
    }

    public string? Address { get; set; }

    internal void Save() => _context.Complete(Address ?? string.Empty);

    internal void Cancel() => _context.Cancel();

    private ValueTask<bool> CanDismissAsync(OverlayDismissRequest request) =>
        string.Equals(Address, _context.Input, StringComparison.Ordinal)
            ? ValueTask.FromResult(true)
            : new ValueTask<bool>(request.ConfirmAsync(DiscardPrompt));
}

internal sealed class DeliveryAddressDemo
{
    private const string InitialAddress = "12 Market Street";
    private readonly IModalService _modals;
    private string _saved = InitialAddress;

    public DeliveryAddressDemo(IModalService modals)
    {
        _modals = modals;
    }

    public async Task<OverlayResult<string>> EditAsync(ModalPresentation presentation)
    {
        var result = await _modals.ShowAsync<string, string>(_saved,
            static context => new DeliveryAddressForm(context), presentation);
        if (result is OverlayResult<string>.Completed accepted)
        {
            _saved = accepted.Value;
        }

        return result;
    }
}

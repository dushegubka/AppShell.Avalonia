namespace AppShell.Avalonia.SampleApp.ViewModels;

using global::AppShell.Avalonia.Overlays;
using Microsoft.Extensions.DependencyInjection;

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
    private readonly IPopupService _popups;
    private readonly IToastService _toasts;
    private string _saved = InitialAddress;

    public DeliveryAddressDemo(IModalService modals, IPopupService popups, IToastService toasts)
    {
        _modals = modals;
        _popups = popups;
        _toasts = toasts;
    }

    public Task<OverlayResult<string>> EditAsync(ModalPresentation presentation) =>
        RememberAsync(_modals.ShowAsync(AppShellOverlays.DeliveryAddress, _saved, presentation));

    public Task<OverlayResult<string>> EditInPopupAsync(PopupAnchorId anchor) =>
        RememberAsync(_popups.ShowAsync(anchor, AppShellOverlays.DeliveryAddress, _saved));

    public Task<OverlayResult<string>> EditInToastAsync() =>
        RememberAsync(_toasts.ShowAsync(AppShellOverlays.DeliveryAddress, _saved));

    private async Task<OverlayResult<string>> RememberAsync(Task<OverlayResult<string>> pending)
    {
        var result = await pending;
        if (result is OverlayResult<string>.Completed accepted)
        {
            _saved = accepted.Value;
        }

        return result;
    }
}

namespace AppShell.Avalonia.Overlays.Dismissal;

using global::AppShell.Avalonia.Overlays.Results;

/// <summary>A pending request to dismiss a dialog or BottomSheet.</summary>
public sealed class OverlayDismissRequest
{
    private readonly Func<string, Task<bool>> _confirm;

    internal OverlayDismissRequest(OverlayDismissal reason, ModalDismissTrigger trigger,
        CancellationToken cancellationToken,
        Func<string, Task<bool>> confirm)
    {
        Reason = reason;
        Trigger = trigger;
        CancellationToken = cancellationToken;
        _confirm = confirm;
    }

    public OverlayDismissal Reason { get; }
    public ModalDismissTrigger Trigger { get; }
    public CancellationToken CancellationToken { get; }

    /// <summary>Shows a confirmation for this request ahead of the regular dialog queue.</summary>
    public Task<bool> ConfirmAsync(string message)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(message);
        return _confirm(message);
    }
}

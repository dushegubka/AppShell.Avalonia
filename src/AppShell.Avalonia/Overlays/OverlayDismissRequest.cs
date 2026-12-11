namespace AppShell.Avalonia.Overlays;

/// <summary>A pending request to dismiss a dialog or BottomSheet.</summary>
public sealed class OverlayDismissRequest
{
    private readonly Func<string, Task<bool>> _confirm;

    internal OverlayDismissRequest(OverlayDismissal reason, CancellationToken cancellationToken,
        Func<string, Task<bool>> confirm)
    {
        Reason = reason;
        CancellationToken = cancellationToken;
        _confirm = confirm;
    }

    public OverlayDismissal Reason { get; }
    public CancellationToken CancellationToken { get; }

    /// <summary>Shows a confirmation for this request ahead of the regular dialog queue.</summary>
    public Task<bool> ConfirmAsync(string message)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(message);
        return _confirm(message);
    }
}

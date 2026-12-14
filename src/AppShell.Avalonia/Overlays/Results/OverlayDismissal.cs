namespace AppShell.Avalonia.Overlays.Results;

public enum OverlayDismissal
{
    Cancelled,
    Dismissed,
    TimedOut,
    HostClosed,
    AnchorUnavailable,
    Replaced,
    DismissedByPolicy,
    PolicyFailed,
    OwnerClosed,
    OwnerInactive,
    UnsupportedPresentation,
    QueueFull
}

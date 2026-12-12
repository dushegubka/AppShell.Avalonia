namespace AppShell.Avalonia.Overlays;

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
    UnsupportedPresentation
}

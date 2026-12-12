namespace AppShell.Avalonia.Overlays.Modals;

using global::AppShell.Avalonia.Overlays.Popups;

public abstract partial record ModalPresentation
{
    /// <summary>
    /// Uses an anchored popup on wide hosts and the selected fallback on narrow hosts.
    /// FallbackOnAnchorLoss also allows an unavailable anchor to move the same form to the fallback.
    /// </summary>
    public sealed record AnchoredAdaptive(
        PopupAnchorId Anchor,
        double WideMinWidth,
        ModalPlacement Fallback,
        bool FallbackOnAnchorLoss = false) : ModalPresentation;
}

namespace AppShell.Avalonia.Overlays;

using global::Avalonia.Controls;
using global::Avalonia.VisualTree;

public sealed partial class AppShellOverlayHost
{
    private enum ModalSurface
    {
        None,
        Dialog,
        BottomSheet,
        AnchoredPopup
    }

    private ModalSurface _modalSurface;

    private static bool IsAdaptive(OverlayPresentation modal) =>
        modal.AdaptivePresentation is not null || modal.AnchoredPresentation is not null;

    private ModalSurface ResolveSurface(OverlayPresentation? modal)
    {
        if (modal is null)
        {
            return ModalSurface.None;
        }

        if (modal.AnchoredPresentation is { } anchored)
        {
            if (!modal.AnchorWasLost && Bounds.Width >= anchored.WideMinWidth)
            {
                return ModalSurface.AnchoredPopup;
            }

            return ResolveModalPlacement(anchored.Fallback);
        }

        if (modal.AdaptivePresentation is { } adaptive)
        {
            return ResolveModalPlacement(Bounds.Width < adaptive.WideMinWidth ? adaptive.Narrow : adaptive.Wide);
        }

        return modal.IsBottomSheet ? ModalSurface.BottomSheet : ModalSurface.Dialog;
    }

    private ModalSurface ResolveModalPlacement(ModalPlacement placement) =>
        placement == ModalPlacement.BottomSheet && _bottomSheetDrawer is not null
            ? ModalSurface.BottomSheet
            : ModalSurface.Dialog;

    private Control? FindPopupAnchor(PopupAnchorId id)
    {
        if (string.IsNullOrEmpty(id.Value))
        {
            return null;
        }

        Control? anchor = null;
        foreach (var visual in this.GetVisualDescendants())
        {
            if (visual is not Control { IsEffectivelyEnabled: true, IsEffectivelyVisible: true } control ||
                !string.Equals(GetPopupAnchor(control), id.Value, StringComparison.Ordinal))
            {
                continue;
            }

            if (anchor is not null)
            {
                return null;
            }

            anchor = control;
        }

        return anchor;
    }

    private Decorator CreateAdaptivePopupContent(OverlayPresentation presentation)
    {
        if (PopupTemplate is { } template)
        {
            return new Decorator { Child = template.Build(presentation), DataContext = presentation };
        }

        var owner = new Decorator();
        SetPresentationContent(owner, presentation);
        return owner;
    }

    private bool CanOpenAdaptivePopup(OverlayPresentation modal) =>
        ReferenceEquals(_modal, modal) && _modalSurface == ModalSurface.AnchoredPopup && !ReferenceEquals(_popup, modal);

    private void ShowAdaptivePopup(OverlayPresentation modal, Control? focusedEditor)
    {
        if (!CanOpenAdaptivePopup(modal))
        {
            return;
        }

        var anchored = modal.AnchoredPresentation!;
        try
        {
            DismissStandalonePopup();
            if (CanOpenAdaptivePopup(modal) && FindPopupAnchor(anchored.Anchor) is { } anchor &&
                OpenPopup(anchored.Anchor, anchor, modal))
            {
                if (focusedEditor is { IsEffectivelyVisible: true, IsEffectivelyEnabled: true } &&
                    modal.ContainsContentView(focusedEditor))
                {
                    focusedEditor.Focus();
                }

                return;
            }
        }
        catch (Exception exception)
        {
            modal.PresentationFailed!(exception);
            return;
        }

        if (ReferenceEquals(_modal, modal) && _modalSurface == ModalSurface.AnchoredPopup)
        {
            MoveFromUnavailableAnchor(modal);
        }
    }

    private void MoveFromUnavailableAnchor(OverlayPresentation popup)
    {
        if (ReferenceEquals(_modal, popup) && popup.AnchoredPresentation?.FallbackOnAnchorLoss == true)
        {
            popup.AnchorWasLost = true;
            SetModal(popup);
        }
        else
        {
            popup.Dismiss(OverlayDismissal.AnchorUnavailable);
        }
    }

    private void HandlePopupAnchorLoss()
    {
        if (_popup is { } popup)
        {
            MoveFromUnavailableAnchor(popup);
        }
    }

    private void DismissStandalonePopup()
    {
        if (_popup is { } popup && !ReferenceEquals(popup, _modal))
        {
            popup.Dismiss(OverlayDismissal.Dismissed);
        }
    }
}

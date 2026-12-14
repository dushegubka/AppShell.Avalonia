namespace AppShell.Avalonia.Overlays.Popups;

using System.ComponentModel;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Overlays.Dismissal;
using global::AppShell.Avalonia.Overlays.Hosting;
using global::AppShell.Avalonia.Overlays.Modals;
using global::AppShell.Avalonia.Overlays.Results;

internal sealed class PopupController
{
    internal OverlayPresentation? Current { get; private set; }
    private Flyout? _flyout;
    private Flyout? _openingFlyout;
    private Control? _anchor;
    private Visual[] _anchorTree = [];
    internal PopupAnchorId AnchorId { get; private set; }

    private readonly AppShellOverlayHost _host;

    internal PopupController(AppShellOverlayHost host)
    {
        _host = host;
    }

    internal void ShowPopup(PopupAnchorId id, OverlayPresentation presentation)
    {
        if (FindPopupAnchor(id) is not { } anchor)
        {
            presentation.Dismiss(OverlayDismissal.AnchorUnavailable);
            return;
        }

        if (Current is { } current && ReferenceEquals(current, _host.Modals.Current))
        {
            presentation.Dismiss(OverlayDismissal.Replaced);
            return;
        }

        var services = _host.Services;
        DismissStandalonePopup();
        if (presentation.CanMount(_host, services) && !OpenPopup(id, anchor, presentation))
        {
            presentation.Dismiss(OverlayDismissal.AnchorUnavailable);
        }
    }

    private bool OpenPopup(PopupAnchorId id, Control anchor, OverlayPresentation presentation)
    {
        var flyout = new Flyout();
        flyout.Content = CreatePopupContent(presentation);

        if (presentation.IsClosed || Current is not null ||
            (presentation.AnchoredPresentation is not null && !CanOpenAdaptivePopup(presentation)) ||
            !anchor.IsAttachedToVisualTree() || !anchor.IsEffectivelyEnabled || !anchor.IsEffectivelyVisible ||
            !string.Equals(AppShellOverlayHost.GetPopupAnchor(anchor), id.Value, StringComparison.Ordinal))
        {
            return false;
        }

        Current = presentation;
        _anchor = anchor;
        AnchorId = id;
        _anchorTree = [_anchor, .. _anchor.GetVisualAncestors()];
        foreach (var visual in _anchorTree)
        {
            visual.PropertyChanged += OnAnchorPropertyChanged;
        }

        _anchor.DetachedFromVisualTree += OnAnchorDetached;
        _flyout = flyout;
        flyout.Closing += OnPopupClosing;
        flyout.Closed += OnPopupClosed;
        _host.Input.ObserveDismissal(presentation, ModalSurface.AnchoredPopup);
        var previousOpening = _openingFlyout;
        _openingFlyout = flyout;
        try
        {
            flyout.ShowAt(anchor);
            if (!ReferenceEquals(_flyout, flyout))
            {
                return false;
            }

            if (!flyout.IsOpen)
            {
                ClosePopup();
                return false;
            }

            _host.Services?.NotifyChanged();
            return true;
        }
        catch
        {
            if (ReferenceEquals(_flyout, flyout))
            {
                ClosePopup();
            }

            throw;
        }
        finally
        {
            _openingFlyout = previousOpening;
            if (!ReferenceEquals(_flyout, flyout))
            {
                HidePopup(flyout);
            }
        }
    }

    private void OnAnchorDetached(object? sender, VisualTreeAttachmentEventArgs e)
    {
        if (ReferenceEquals(sender, _anchor))
        {
            HandlePopupAnchorLoss();
        }
    }

    private void OnAnchorPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        var hidden = e.Property == Visual.IsVisibleProperty && e.NewValue is false &&
                     sender is Visual visual && _anchorTree.Contains(visual);
        var disabled = ReferenceEquals(sender, _anchor) &&
                       e.Property == Control.IsEffectivelyEnabledProperty && e.NewValue is false;
        var renamed = e.Property == AppShellOverlayHost.PopupAnchorProperty && sender is Control control &&
                      ReferenceEquals(control, _anchor) && !string.Equals(AppShellOverlayHost.GetPopupAnchor(control),
                          AnchorId.Value, StringComparison.Ordinal);
        if (hidden || disabled || renamed)
        {
            HandlePopupAnchorLoss();
        }
    }

    private void OnPopupClosing(object? sender, CancelEventArgs args)
    {
        if (args.Cancel || !ReferenceEquals(sender, _flyout) || Current is not { } popup)
        {
            return;
        }

        if (!_host.Input.EffectiveDismissal.HasFlag(ModalDismissal.Backdrop) || popup.DismissalGuard is not null)
        {
            args.Cancel = true;
            _host.Input.RequestUserDismissal(popup, ModalDismissal.Backdrop, ModalDismissTrigger.Backdrop);
        }
    }

    private void OnPopupClosed(object? sender, EventArgs e)
    {
        if (ReferenceEquals(sender, _flyout))
        {
            if (_anchor is not { IsEffectivelyEnabled: true, IsEffectivelyVisible: true } anchor ||
                !anchor.IsAttachedToVisualTree())
            {
                HandlePopupAnchorLoss();
            }
            else
            {
                Current?.Dismiss(OverlayDismissal.Dismissed);
            }
        }
    }

    internal void ClosePopup(bool notify = true)
    {
        Current = null;
        _host.Input.ObserveDismissal(_host.Modals.Current, _host.Modals.Surface);
        foreach (var visual in _anchorTree)
        {
            visual.PropertyChanged -= OnAnchorPropertyChanged;
        }

        _anchorTree = [];
        if (_anchor is { } anchor)
        {
            anchor.DetachedFromVisualTree -= OnAnchorDetached;
            _anchor = null;
        }

        if (_flyout is { } flyout)
        {
            _flyout = null;
            flyout.Closing -= OnPopupClosing;
            flyout.Closed -= OnPopupClosed;
            // ShowAt can attach the form before it finishes subscribing to the anchor.
            if (!ReferenceEquals(flyout, _openingFlyout))
            {
                HidePopup(flyout);
            }
        }

        if (notify)
        {
            _host.Services?.NotifyChanged();
        }
    }

    private static void HidePopup(Flyout flyout)
    {
        flyout.Hide();
        flyout.Content = null;
    }

    private Control? FindPopupAnchor(PopupAnchorId id)
    {
        if (string.IsNullOrEmpty(id.Value))
        {
            return null;
        }

        Control? anchor = null;
        foreach (var visual in _host.GetVisualDescendants())
        {
            if (visual is not Control { IsEffectivelyEnabled: true, IsEffectivelyVisible: true } control ||
                !string.Equals(AppShellOverlayHost.GetPopupAnchor(control), id.Value, StringComparison.Ordinal))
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

    private Decorator CreatePopupContent(OverlayPresentation presentation)
    {
        if (_host.PopupTemplate is { } template)
        {
            return new Decorator { Child = template.Build(presentation), DataContext = presentation };
        }

        var owner = new Decorator();
        AppShellOverlayHost.SetPresentationContent(owner, presentation);
        return owner;
    }

    private bool CanOpenAdaptivePopup(OverlayPresentation modal) =>
        ReferenceEquals(_host.Modals.Current, modal) && _host.Modals.Surface == ModalSurface.AnchoredPopup &&
        !ReferenceEquals(Current, modal);

    internal void ShowAdaptivePopup(OverlayPresentation modal, Control? focusedEditor)
    {
        if (!CanOpenAdaptivePopup(modal))
        {
            return;
        }

        var anchorId = modal.SuspendedAnchor ?? modal.AnchoredPresentation!.Anchor;
        try
        {
            DismissStandalonePopup();
            if (CanOpenAdaptivePopup(modal) && FindPopupAnchor(anchorId) is { } anchor &&
                OpenPopup(anchorId, anchor, modal))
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

        if (ReferenceEquals(_host.Modals.Current, modal) && _host.Modals.Surface == ModalSurface.AnchoredPopup)
        {
            MoveFromUnavailableAnchor(modal);
        }
    }

    private void MoveFromUnavailableAnchor(OverlayPresentation popup)
    {
        if (ReferenceEquals(_host.Modals.Current, popup) && popup.AnchoredPresentation?.FallbackOnAnchorLoss == true)
        {
            popup.AnchorWasLost = true;
            _host.Modals.SetModal(popup);
        }
        else
        {
            popup.Dismiss(OverlayDismissal.AnchorUnavailable);
        }
    }

    private void HandlePopupAnchorLoss()
    {
        if (Current is { } popup)
        {
            MoveFromUnavailableAnchor(popup);
        }
    }

    internal void DismissStandalonePopup()
    {
        if (Current is { } popup && !ReferenceEquals(popup, _host.Modals.Current))
        {
            popup.Dismiss(OverlayDismissal.Dismissed);
        }
    }
}

namespace AppShell.Avalonia.Overlays.Popups;

using System.ComponentModel;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Input;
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
    private OverlayPresentation? _exiting;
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
        StopExit();
        var content = CreatePopupContent(presentation);
        var flyout = new Flyout { Content = content };

        if (presentation.IsClosed || Current is not null ||
            (presentation.Modal.Anchored is not null && !CanOpenAdaptivePopup(presentation)) ||
            !anchor.IsAttachedToVisualTree() || !anchor.IsEffectivelyEnabled || !anchor.IsEffectivelyVisible ||
            AppShellOverlayHost.GetPopupAnchor(anchor) != id)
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

            _host.Motion.Enter(presentation, content, AppShellOverlayHost.PopupTransitionProperty);
            presentation.NotifyPresented();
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
                       e.Property == InputElement.IsEffectivelyEnabledProperty && e.NewValue is false;
        var renamed = e.Property == AppShellOverlayHost.PopupAnchorProperty && sender is Control control &&
                      ReferenceEquals(control, _anchor) && AppShellOverlayHost.GetPopupAnchor(control) != AnchorId;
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

        if (_host.PopupTransition is not null ||
            !_host.Input.EffectiveDismissal.HasFlag(ModalDismissal.Backdrop) || popup.Modal.Guard is not null)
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
        var popup = Current;
        Current = null;
        _host.Input.ObserveDismissal(_host.Modals.Current, _host.Modals.Surface);
        if (_flyout is { } flyout && popup is not null)
        {
            _flyout = null;
            flyout.Closing -= OnPopupClosing;
            flyout.Closed -= OnPopupClosed;
            // ShowAt can attach the form before it finishes subscribing to the anchor.
            if (ReferenceEquals(flyout, _openingFlyout))
            {
                _host.Motion.Stop(popup);
                ReleaseAnchor();
            }
            else
            {
                FinishPopup(popup, flyout);
            }
        }

        if (notify)
        {
            _host.Services?.NotifyChanged();
        }
    }

    private void FinishPopup(OverlayPresentation popup, Flyout flyout)
    {
        var anchor = _anchor;
        if (popup.IsClosed && flyout.IsOpen && anchor is { IsEffectivelyEnabled: true, IsEffectivelyVisible: true } &&
            anchor.IsAttachedToVisualTree() && AppShellOverlayHost.GetPopupAnchor(anchor) == AnchorId)
        {
            _exiting = popup;
            if (_host.Motion.Exit(popup, Cleanup))
            {
                if (ReferenceEquals(_exiting, popup))
                {
                    // The native light-dismiss layer outlives the logical popup during the exit.
                    flyout.Popup.OverlayDismissEventPassThrough = true;
                    flyout.Popup.Child?.SetCurrentValue(InputElement.IsHitTestVisibleProperty, false);
                    anchor.Focus();
                }

                return;
            }
        }
        else
        {
            _host.Motion.Stop(popup);
        }

        Cleanup();

        void Cleanup()
        {
            _exiting = null;
            ReleaseAnchor();
            HidePopup(flyout);
        }
    }

    private void StopExit()
    {
        if (_exiting is { } popup)
        {
            _host.Motion.Stop(popup);
        }
    }

    private void ReleaseAnchor()
    {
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
                AppShellOverlayHost.GetPopupAnchor(control) != id ||
                !ReferenceEquals(control.FindAncestorOfType<AppShellOverlayHost>(), _host))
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

        var anchorId = modal.Modal.SuspendedAnchor ?? modal.Modal.Anchored!.Anchor;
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
            modal.Fail(exception);
            return;
        }

        if (ReferenceEquals(_host.Modals.Current, modal) && _host.Modals.Surface == ModalSurface.AnchoredPopup)
        {
            MoveFromUnavailableAnchor(modal);
        }
    }

    private void MoveFromUnavailableAnchor(OverlayPresentation popup)
    {
        if (ReferenceEquals(_host.Modals.Current, popup) && popup.Modal.Anchored?.FallbackOnAnchorLoss == true)
        {
            popup.Modal.AnchorWasLost = true;
            _host.Modals.SetModal(popup);
        }
        else
        {
            popup.Dismiss(OverlayDismissal.AnchorUnavailable);
        }
    }

    private void HandlePopupAnchorLoss()
    {
        StopExit();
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

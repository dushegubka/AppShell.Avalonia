namespace AppShell.Avalonia.Overlays.Modals;

using global::Avalonia.Controls;
using global::Avalonia.Controls.Presenters;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Input;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Overlays.Hosting;
using global::AppShell.Avalonia.Overlays.Results;

internal sealed class ModalStack
{
    internal ModalQueue Queue => field ??= new ModalQueue();
    private readonly List<OverlayPresentation> _modals = [];
    internal OverlayPresentation? Current { get; private set; }
    private bool _closingModals;
    private IInputElement? _previousFocus;
    internal ModalSurface Surface { get; private set; }

    private readonly AppShellOverlayHost _host;

    internal ModalStack(AppShellOverlayHost host)
    {
        _host = host;
    }

    internal void ShowDialog(OverlayPresentation presentation) => ShowModal(presentation);

    internal bool IsActiveModal(OverlayPresentation presentation) =>
        ReferenceEquals(_host.Popups.Current ?? Current, presentation) && !presentation.IsClosed;

    internal void ShowBottomSheet(OverlayPresentation presentation)
    {
        _host.Drawer.PrepareBottomSheet(presentation);
        ShowModal(presentation);
    }

    private void ShowModal(OverlayPresentation presentation)
    {
        // Closing a popup notifies application code, which can cancel this request
        // or disconnect the host before the new modal is in its queue.
        var services = _host.Services;
        _host.Popups.DismissStandalonePopup();
        if (!presentation.CanMount(_host, services))
        {
            return;
        }

        _modals.Add(presentation);
        if (Current is null)
        {
            _previousFocus = TopLevel.GetTopLevel(_host)?.FocusManager?.GetFocusedElement();
            SetModal(presentation);
        }
    }

    internal bool TryRemove(OverlayPresentation presentation)
    {
        if (!ReferenceEquals(_host.Popups.Current, presentation))
        {
            return RemoveModal(presentation);
        }

        try
        {
            _host.Popups.ClosePopup();
        }
        finally
        {
            // Flyout detachment can throw or close another modal. Look up the slot only after teardown.
            RemoveModal(presentation);
        }

        return true;
    }

    private bool RemoveModal(OverlayPresentation presentation)
    {
        var modalIndex = _modals.IndexOf(presentation);
        if (modalIndex >= 0)
        {
            _modals.RemoveAt(modalIndex);
            if (ReferenceEquals(Current, presentation))
            {
                var next = _closingModals ? null : _modals.FirstOrDefault();
                var restoreFocus = ReferenceEquals(next, presentation.Modal.Parent)
                    ? presentation.Modal.ParentFocus
                    : null;
                SetModal(next, restoreFocus);
                // A property observer may run a nested message loop while SetModal publishes the change.
                if (Current is null && !_closingModals)
                {
                    Queue.Advance();
                }

                if (Current is null && _previousFocus is { } focus)
                {
                    _previousFocus = null;
                    if (focus is Control { IsEffectivelyEnabled: true, IsEffectivelyVisible: true } control &&
                        ReferenceEquals(TopLevel.GetTopLevel(control), TopLevel.GetTopLevel(_host)))
                    {
                        focus.Focus();
                    }
                }
            }
            else
            {
                CloseChildWhenOwnerCloses(modalIndex, presentation);
            }

            presentation.Modal.Parent = null;
            presentation.Modal.ParentFocus = null;
        }

        return modalIndex >= 0;
    }

    internal void ClosePresentations()
    {
        _previousFocus = null;
        _closingModals = true;
        Queue.Close();
        try
        {
            _host.Popups.Current?.Dismiss(OverlayDismissal.HostClosed);
            foreach (var modal in _modals.ToArray())
            {
                modal.Dismiss(OverlayDismissal.HostClosed);
            }
        }
        finally
        {
            _closingModals = false;
        }

        // A terminal close must release the drawer content even when the render clock has stopped.
        _host.Drawer.ClearDrawerContent();
    }

    internal void UpdateAdaptiveModal(OverlayPresentation modal)
    {
        if (ResolveSurface(modal) != Surface)
        {
            SetModal(modal);
        }
    }

    internal void SetModal(OverlayPresentation? modal, Control? focusedEditor = null)
    {
        var previousDialog = _host.Dialog;
        var previousSheet = _host.BottomSheet;
        var hadModal = _host.HasModal;
        var wasContentBlocked = _host.IsContentBlocked;
        focusedEditor ??= modal is not null && ReferenceEquals(Current, modal)
            ? TopLevel.GetTopLevel(_host)?.FocusManager?.GetFocusedElement() as Control
            : null;
        var surface = ResolveSurface(modal);
        if (_host.Popups.Current is { } previousPopup && ReferenceEquals(previousPopup, Current) &&
            (!ReferenceEquals(previousPopup, modal) || surface != ModalSurface.AnchoredPopup))
        {
            _host.Popups.ClosePopup();
        }

        Current = modal;
        Surface = surface;
        if (surface is ModalSurface.Dialog or ModalSurface.BottomSheet)
        {
            modal?.NotifyPresented();
        }

        _host.Input.ObserveDismissal(modal, surface);

        _host.UpdateParentDialog(modal);
        _host.NotifyModalChanged(previousDialog, previousSheet, wasContentBlocked, hadModal);

        if (modal is not null && surface == ModalSurface.AnchoredPopup)
        {
            // A native flyout can force layout. Open it after the host and anchor have finished arranging.
            Dispatcher.UIThread.Post(() => _host.Popups.ShowAdaptivePopup(modal, focusedEditor),
                DispatcherPriority.Loaded);
        }
        else if (modal is not null)
        {
            Dispatcher.UIThread.Post(() => FocusModal(modal, focusedEditor), DispatcherPriority.Loaded);
        }
    }

    private void FocusModal(OverlayPresentation modal, Control? focusedEditor)
    {
        if (!ReferenceEquals(Current, modal))
        {
            return;
        }

        if (Surface == ModalSurface.BottomSheet &&
            (_host.Drawer.BottomSheetDrawer is not { } drawer || !drawer.IsAttachedToVisualTree()))
        {
            modal.Dismiss(OverlayDismissal.HostClosed);
            return;
        }

        var visible = _host.GetVisualDescendants().OfType<Control>()
            .Where(control => control.IsEffectivelyVisible && control.IsEffectivelyEnabled);
        var presenter = visible.OfType<ContentPresenter>()
                            .FirstOrDefault(control => ReferenceEquals(control.Content, modal)) ??
                        visible.FirstOrDefault(control => control.Name == "DialogPresenter");
        if (presenter is not null && focusedEditor is { IsEffectivelyEnabled: true, IsEffectivelyVisible: true } &&
            focusedEditor.GetVisualAncestors().Contains(presenter) && focusedEditor.Focus())
        {
            return;
        }

        var target = presenter?.GetVisualDescendants().OfType<Control>()
            .FirstOrDefault(control => control.Focusable && control.IsEffectivelyEnabled &&
                                       control.IsEffectivelyVisible &&
                                       (control is not Thumb thumb ||
                                        !AppShellOverlayHost.GetIsBottomSheetResizeHandle(thumb)));
        if ((target ?? presenter)?.Focus() != true && Surface == ModalSurface.BottomSheet)
        {
            _host.Drawer.BottomSheetDrawer?.Focus();
        }
    }

    internal OverlayDismissal? GetChildModalRejection(
        OverlayPresentation owner, ParentModalVisibility parentVisibility, bool childIsFixedDialog)
    {
        if (_closingModals)
        {
            return OverlayDismissal.HostClosed;
        }

        if (owner.IsClosed)
        {
            return OverlayDismissal.OwnerClosed;
        }

        if (!IsActiveModal(owner))
        {
            return OverlayDismissal.OwnerInactive;
        }

        if (parentVisibility == ParentModalVisibility.KeepVisible &&
            (!_host.HasParentDialogPresenter || !ReferenceEquals(owner, _host.Dialog) || !IsFixedDialog(owner) ||
             !childIsFixedDialog))
        {
            return OverlayDismissal.UnsupportedPresentation;
        }

        return null;
    }

    internal void ShowChildModal(OverlayPresentation owner, OverlayPresentation child,
        ParentModalVisibility parentVisibility, bool isBottomSheet = false)
    {
        if (isBottomSheet)
        {
            _host.Drawer.PrepareBottomSheet(child);
        }

        if (GetChildModalRejection(owner, parentVisibility, IsFixedDialog(child)) is { } rejection)
        {
            child.Dismiss(rejection);
            return;
        }

        var focused = TopLevel.GetTopLevel(_host)?.FocusManager.GetFocusedElement() as Control;
        if (ReferenceEquals(owner, _host.Popups.Current) && !ReferenceEquals(owner, Current))
        {
            var services = _host.Services;
            var anchor = _host.Popups.AnchorId;
            _host.Popups.ClosePopup(notify: false);

            // Detaching the popup can run application code before either entry
            // belongs to the modal stack. Restore the parent if only the child was cancelled.
            if (!owner.CanMount(_host, services) || _closingModals)
            {
                child.Dismiss(ReferenceEquals(services?.Host, _host)
                    ? OverlayDismissal.OwnerClosed
                    : OverlayDismissal.HostClosed);
                return;
            }

            owner.Modal.SuspendedAnchor = anchor;
            _modals.Insert(0, owner);
            if (!child.CanMount(_host, services))
            {
                // Use the ordinary restore path so template errors complete the parent task.
                SetModal(owner, focused);
                return;
            }
        }
        else
        {
            var services = _host.Services;
            _host.Popups.DismissStandalonePopup();
            if (!child.CanMount(_host, services))
            {
                return;
            }

            if (GetChildModalRejection(owner, parentVisibility, IsFixedDialog(child)) is { } afterPopup)
            {
                child.Dismiss(afterPopup);
                return;
            }
        }

        child.Modal.Parent = owner;
        child.Modal.ParentVisibility = parentVisibility;
        child.Modal.ParentFocus = focused;
        _modals.Insert(0, child);
        SetModal(child);
    }

    private static bool IsFixedDialog(OverlayPresentation modal) =>
        !modal.Modal.IsBottomSheet && modal.Modal.Adaptive is null && modal.Modal.Anchored is null;

    private void CloseChildWhenOwnerCloses(int ownerIndex, OverlayPresentation owner)
    {
        if (_closingModals || ownerIndex == 0)
        {
            return;
        }

        var child = _modals[ownerIndex - 1];
        if (ReferenceEquals(child.Modal.Parent, owner))
        {
            // If several ancestors close together, return focus to the first one that survives.
            child.Modal.Parent = owner.Modal.Parent;
            child.Modal.ParentFocus = owner.Modal.ParentFocus;
            child.Dismiss(OverlayDismissal.OwnerClosed);
        }
    }

    internal static bool IsAdaptive(OverlayPresentation modal) =>
        modal.Modal.Adaptive is not null || modal.Modal.Anchored is not null;

    private ModalSurface ResolveSurface(OverlayPresentation? modal)
    {
        if (modal is null)
        {
            return ModalSurface.None;
        }

        if (modal.Modal.SuspendedAnchor is not null)
        {
            return ModalSurface.AnchoredPopup;
        }

        if (modal.Modal.Anchored is { } anchored)
        {
            if (!modal.Modal.AnchorWasLost && _host.Bounds.Width >= anchored.WideMinWidth)
            {
                return ModalSurface.AnchoredPopup;
            }

            return ResolveModalPlacement(anchored.Fallback);
        }

        if (modal.Modal.Adaptive is { } adaptive)
        {
            return ResolveModalPlacement(_host.Bounds.Width < adaptive.WideMinWidth ? adaptive.Narrow : adaptive.Wide);
        }

        return modal.Modal.IsBottomSheet ? ModalSurface.BottomSheet : ModalSurface.Dialog;
    }

    private ModalSurface ResolveModalPlacement(ModalPlacement placement) =>
        placement == ModalPlacement.BottomSheet && _host.Drawer.BottomSheetDrawer is not null
            ? ModalSurface.BottomSheet
            : ModalSurface.Dialog;
}

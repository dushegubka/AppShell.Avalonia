namespace AppShell.Avalonia.Overlays;

using global::Avalonia;
using global::Avalonia.Controls;


public sealed partial class AppShellOverlayHost
{
    private const string ParentDialogPresenterPart = "PART_ParentDialogPresenter";

    public static readonly DirectProperty<AppShellOverlayHost, OverlayPresentation?> ParentDialogProperty =
        AvaloniaProperty.RegisterDirect<AppShellOverlayHost, OverlayPresentation?>(
            nameof(ParentDialog), host => host.ParentDialog);

    private bool _hasParentDialogPresenter;
    private OverlayPresentation? _parentDialog;

    /// <summary>The inactive parent dialog to render behind the current modal.</summary>
    public OverlayPresentation? ParentDialog => _parentDialog;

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
            (!_hasParentDialogPresenter || !ReferenceEquals(owner, Dialog) || !IsFixedDialog(owner) || !childIsFixedDialog))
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
            PrepareBottomSheet(child);
        }

        if (GetChildModalRejection(owner, parentVisibility, IsFixedDialog(child)) is { } rejection)
        {
            child.Dismiss(rejection);
            return;
        }

        var focused = TopLevel.GetTopLevel(this)?.FocusManager.GetFocusedElement() as Control;
        if (ReferenceEquals(owner, _popup) && !ReferenceEquals(owner, _modal))
        {
            // Keep the owner in the queue while only the child is presented.
            owner.SuspendedAnchor = _anchorId;
            ClosePopup(notify: false);
            if (owner.IsClosed || _closingModals)
            {
                child.Dismiss(OverlayDismissal.OwnerClosed);
                return;
            }

            _modals.Insert(0, owner);
        }
        else
        {
            DismissStandalonePopup();
            if (GetChildModalRejection(owner, parentVisibility, IsFixedDialog(child)) is { } afterPopup)
            {
                child.Dismiss(afterPopup);
                return;
            }
        }

        child.ModalParent = owner;
        child.ParentVisibility = parentVisibility;
        child.ModalParentFocus = focused;
        _modals.Insert(0, child);
        SetModal(child);
    }

    private static bool IsFixedDialog(OverlayPresentation modal) =>
        !modal.IsBottomSheet && modal.AdaptivePresentation is null && modal.AnchoredPresentation is null;

    private void UpdateParentDialog(OverlayPresentation? modal)
    {
        var parent = _hasParentDialogPresenter && modal?.ParentVisibility == ParentModalVisibility.KeepVisible
            ? modal.ModalParent
            : null;
        SetAndRaise(ParentDialogProperty, ref _parentDialog, parent);
    }

    private void CloseChildWhenOwnerCloses(int ownerIndex, OverlayPresentation owner)
    {
        if (_closingModals || ownerIndex == 0)
        {
            return;
        }

        var child = _modals[ownerIndex - 1];
        if (ReferenceEquals(child.ModalParent, owner))
        {
            // If several ancestors close together, return focus to the first one that survives.
            child.ModalParent = owner.ModalParent;
            child.ModalParentFocus = owner.ModalParentFocus;
            child.Dismiss(OverlayDismissal.OwnerClosed);
        }
    }
}

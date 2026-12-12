namespace AppShell.Avalonia.Overlays;

using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Input;
using global::Avalonia.Interactivity;
using global::Avalonia.VisualTree;

public sealed partial class AppShellOverlayHost
{
    private OverlayPresentation? _dismissTarget;
    private ModalOptions? _dismissOptions;
    private Control? _dismissForm;
    private IPointer? _sheetPointer;

    private ModalDismissal EffectiveDismissal =>
        (_dismissForm is null ? null : Modal.GetDismissOn(_dismissForm)) ??
        _dismissOptions?.DismissOn ??
        (_modalSurface == ModalSurface.Dialog && _popup is null ? ModalOptions.DialogDefaults : ModalDismissal.All);

    internal void RefreshDismissal() =>
        ObserveDismissal(_popup ?? _modal, _popup is null ? _modalSurface : ModalSurface.AnchoredPopup);

    private void ObserveDismissal(OverlayPresentation? target, ModalSurface surface)
    {
        if (_dismissTarget is { } previous)
        {
            previous.FormReady -= AttachDismissalForm;
            previous.IsDismissalActive = false;
        }

        if (_dismissOptions is not null)
        {
            _dismissOptions.PropertyChanged -= OnDismissOptionsChanged;
        }

        DetachDismissalForm();
        _sheetPointer = null;
        _dismissTarget = target;
        var shell = Session?.AttachedShell;
        _dismissOptions = surface switch
        {
            ModalSurface.Dialog => shell?.Dialogs,
            ModalSurface.BottomSheet => shell?.BottomSheets,
            ModalSurface.AnchoredPopup => shell?.Popups,
            _ => null
        };

        if (_dismissOptions is not null)
        {
            _dismissOptions.PropertyChanged += OnDismissOptionsChanged;
        }

        if (target is not null)
        {
            target.IsDismissalActive = true;
            target.FormReady += AttachDismissalForm;
            AttachDismissalForm();
        }
    }

    private void AttachDismissalForm()
    {
        var form = _dismissTarget?.Form ?? _dismissTarget?.Content as Control;
        if (!ReferenceEquals(form, _dismissForm))
        {
            DetachDismissalForm();
            _dismissForm = form;
            if (form is not null && _dismissTarget is { } target)
            {
                form.SetValue(Modal.DismissCommandProperty, target.FormDismissCommand);
                form.PropertyChanged += OnDismissOptionsChanged;
                if (_modalSurface == ModalSurface.AnchoredPopup || _popup is not null)
                {
                    form.AddHandler(KeyDownEvent, OnModalKeyDown, RoutingStrategies.Bubble);
                }
            }
        }

        UpdateDismissalControls();
    }

    private void DetachDismissalForm()
    {
        if (_dismissForm is { } form)
        {
            _dismissForm = null;
            form.PropertyChanged -= OnDismissOptionsChanged;
            form.RemoveHandler(KeyDownEvent, OnModalKeyDown);
            form.ClearValue(Modal.DismissCommandProperty);
        }
    }

    private void OnDismissOptionsChanged(object? sender, AvaloniaPropertyChangedEventArgs args)
    {
        if (args.Property == Modal.DismissOnProperty || args.Property == ModalOptions.DismissOnProperty)
        {
            UpdateDismissalControls();
        }
    }

    private void UpdateDismissalControls()
    {
        var flags = EffectiveDismissal;
        _dismissTarget?.SetCloseButtonVisible(flags.HasFlag(ModalDismissal.CloseButton));
        if (BottomSheet is not null && _bottomSheetDrawer is { } drawer)
        {
            drawer.SetCurrentValue(DrawerPage.IsGestureEnabledProperty, flags.HasFlag(ModalDismissal.Swipe));
        }
    }

    private void RequestUserDismissal(OverlayPresentation target, ModalDismissal flag, ModalDismissTrigger trigger)
    {
        if (ReferenceEquals(target, _dismissTarget) && EffectiveDismissal.HasFlag(flag))
        {
            target.RequestDismiss(OverlayDismissal.Dismissed, trigger);
        }
    }

    private void OnDrawerKeyDown(object? sender, KeyEventArgs args)
    {
        // DrawerPage and its inner SplitView close on any Escape, even with modifiers.
        if (BottomSheet is not null && _popup is null && args.Key == Key.Escape)
        {
            OnModalKeyDown(sender, args);
            args.Handled = true;
        }
    }

    private void OnModalKeyDown(object? sender, KeyEventArgs args)
    {
        if (args.Handled || _dismissTarget is not { } target)
        {
            return;
        }

        if (args.Key == Key.Escape && args.KeyModifiers == KeyModifiers.None)
        {
            args.Handled = true;
            RequestUserDismissal(target, ModalDismissal.Escape, ModalDismissTrigger.Escape);
            return;
        }

        if (!EffectiveDismissal.HasFlag(ModalDismissal.Shortcut) || _dismissOptions is null)
        {
            return;
        }

        foreach (var gesture in _dismissOptions.DismissGestures)
        {
            if (gesture.Matches(args))
            {
                args.Handled = true;
                target.RequestDismiss(OverlayDismissal.Dismissed, ModalDismissTrigger.Shortcut);
                return;
            }
        }
    }

    private static void OnModalSwipe(DrawerPage drawer, SwipeGestureEventArgs args)
    {
        if (args.SwipeDirection is not (SwipeDirection.Up or SwipeDirection.Down) || !ReferenceEquals(args.Source, drawer) ||
            drawer.FindAncestorOfType<AppShellOverlayHost>() is not { } host ||
            !ReferenceEquals(host._bottomSheetDrawer, drawer) || host.BottomSheet is not { } sheet)
        {
            return;
        }

        // Consume the routed gesture before DrawerPage's instance handler closes the pane.
        args.Handled = true;
        if (host._sheetPointer is not null)
        {
            host._sheetPointer = null;
            if (sheet.Detents is not null && host.BottomSheetScrollMode == BottomSheetScrollMode.HandleOnly)
            {
                return;
            }

            var upward = args.SwipeDirection == SwipeDirection.Up;
            if (host.BottomSheetScrollMode != BottomSheetScrollMode.Default &&
                host.SetBottomSheetDetent(sheet.DetentIndex + (upward ? 1 : -1)))
            {
                return;
            }

            if (!upward)
            {
                host.RequestUserDismissal(sheet, ModalDismissal.Swipe, ModalDismissTrigger.Swipe);
            }
        }
    }

    private void OnModalPointerPressed(object? sender, PointerPressedEventArgs args)
    {
        if (BottomSheet is null || args.Source is not Visual source)
        {
            return;
        }

        var role = GetInputRole(source);
        _sheetPointer = role == InputRole.Surface ? args.Pointer : null;
        if (role == InputRole.Backdrop)
        {
            args.Handled = true;
        }
    }

    private void OnModalPointerReleased(object? sender, PointerReleasedEventArgs args)
    {
        if (ReferenceEquals(args.Pointer, _sheetPointer))
        {
            _sheetPointer = null;
        }

        // SplitView also listens for releases outside the pane on TopLevel.
        if (BottomSheet is not null && args.Source is Visual source && GetInputRole(source) == InputRole.Backdrop)
        {
            args.Handled = true;
        }
    }

    private void OnModalTapped(object? sender, TappedEventArgs args)
    {
        if (_modal is { } target && _popup is null && args.Source is Visual source &&
            GetInputRole(source) == InputRole.Backdrop)
        {
            args.Handled = true;
            RequestUserDismissal(target, ModalDismissal.Backdrop, ModalDismissTrigger.Backdrop);
        }
    }

    private enum InputRole
    {
        None,
        Surface,
        Backdrop
    }

    private InputRole GetInputRole(Visual source)
    {
        for (Visual? current = source; current is not null && current != this; current = current.GetVisualParent())
        {
            if (current is Control control)
            {
                if (Modal.GetIsSurface(control))
                {
                    return InputRole.Surface;
                }

                if (Modal.GetIsBackdrop(control))
                {
                    return InputRole.Backdrop;
                }
            }
        }

        return InputRole.None;
    }
}

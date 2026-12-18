namespace AppShell.Avalonia.Overlays.Dismissal;

using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Input;
using global::Avalonia.Interactivity;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Overlays.BottomSheets;
using global::AppShell.Avalonia.Overlays.Hosting;
using global::AppShell.Avalonia.Overlays.Modals;
using global::AppShell.Avalonia.Overlays.Results;

internal sealed class ModalInput
{
    internal OverlayPresentation? DismissTarget { get; private set; }
    private ModalOptions? _dismissOptions;
    private Control? _dismissForm;
    private IPointer? _sheetPointer;

    internal void CancelSheetPointer() => _sheetPointer = null;

    private readonly AppShellOverlayHost _host;

    internal ModalInput(AppShellOverlayHost host)
    {
        _host = host;
    }

    internal ModalDismissal EffectiveDismissal =>
        (_dismissForm is null ? null : Modal.GetDismissOn(_dismissForm)) ??
        _dismissOptions?.DismissOn ??
        (_host.Modals.Surface == ModalSurface.Dialog && _host.Popups.Current is null
            ? ModalOptions.DialogDefaults
            : ModalDismissal.All);

    internal void RefreshDismissal() =>
        ObserveDismissal(_host.Popups.Current ?? _host.Modals.Current,
            _host.Popups.Current is null ? _host.Modals.Surface : ModalSurface.AnchoredPopup);

    internal void ObserveDismissal(OverlayPresentation? target, ModalSurface surface)
    {
        if (DismissTarget is { } previous)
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
        DismissTarget = target;
        var shell = _host.Owner?.AttachedShell;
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
        var form = DismissTarget?.Form ?? DismissTarget?.Content as Control;
        if (!ReferenceEquals(form, _dismissForm))
        {
            DetachDismissalForm();
            _dismissForm = form;
            if (form is not null && DismissTarget is { } target)
            {
                form.SetValue(Modal.DismissCommandProperty, target.FormDismissCommand);
                form.PropertyChanged += OnDismissOptionsChanged;
                if (_host.Modals.Surface == ModalSurface.AnchoredPopup || _host.Popups.Current is not null)
                {
                    form.AddHandler(InputElement.KeyDownEvent, OnModalKeyDown, RoutingStrategies.Bubble);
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
            form.RemoveHandler(InputElement.KeyDownEvent, OnModalKeyDown);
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

    internal void UpdateDismissalControls()
    {
        var flags = EffectiveDismissal;
        DismissTarget?.SetCloseButtonVisible(flags.HasFlag(ModalDismissal.CloseButton));
        if (_host.BottomSheet is not null && _host.Drawer.BottomSheetDrawer is { } drawer)
        {
            drawer.SetCurrentValue(DrawerPage.IsGestureEnabledProperty, flags.HasFlag(ModalDismissal.Swipe));
        }
    }

    internal void RequestUserDismissal(OverlayPresentation target, ModalDismissal flag, ModalDismissTrigger trigger)
    {
        if (ReferenceEquals(target, DismissTarget) && EffectiveDismissal.HasFlag(flag))
        {
            target.RequestDismiss(OverlayDismissal.Dismissed, trigger);
        }
    }

    internal OverlayPresentation? TopDismissibleOverlay =>
        _host.Popups.Current ?? _host.Modals.Current ??
        _host.Stack.Toasts.LastOrDefault(static item => item.Toast.IsInteractive);

    internal void OnBackRequested(object? sender, RoutedEventArgs e)
    {
        if (!e.Handled && TryDismissTop())
        {
            e.Handled = true;
        }
    }

    internal bool TryDismissTop()
    {
        var active = TopDismissibleOverlay;
        if (active is not null && (ReferenceEquals(active, _host.Popups.Current) ||
                                   ReferenceEquals(active, _host.Modals.Current)))
        {
            RequestUserDismissal(active, ModalDismissal.Back, ModalDismissTrigger.Back);
        }
        else
        {
            active?.RequestDismiss(OverlayDismissal.Dismissed);
        }

        return active is not null;
    }

    internal void OnDrawerKeyDown(object? sender, KeyEventArgs args)
    {
        // DrawerPage and its inner SplitView close on any Escape, even with modifiers.
        if (_host.BottomSheet is not null && _host.Popups.Current is null && args.Key == Key.Escape)
        {
            OnModalKeyDown(sender, args);
            args.Handled = true;
        }
    }

    internal void OnModalKeyDown(object? sender, KeyEventArgs args)
    {
        if (args.Handled || DismissTarget is not { } target)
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

    internal static void OnModalSwipe(DrawerPage drawer, SwipeGestureEventArgs args)
    {
        if (args.SwipeDirection is not (SwipeDirection.Up or SwipeDirection.Down) ||
            !ReferenceEquals(args.Source, drawer) ||
            drawer.FindAncestorOfType<AppShellOverlayHost>() is not { } host ||
            !ReferenceEquals(host.Drawer.BottomSheetDrawer, drawer) || host.BottomSheet is not { } sheet)
        {
            return;
        }

        // Consume the routed gesture before DrawerPage's instance handler closes the pane.
        args.Handled = true;
        if (host.Input._sheetPointer is not null)
        {
            host.Input._sheetPointer = null;
            if (sheet.Modal.Detents is not null && host.BottomSheetScrollMode == BottomSheetScrollMode.HandleOnly)
            {
                return;
            }

            var upward = args.SwipeDirection == SwipeDirection.Up;
            if (host.BottomSheetScrollMode != BottomSheetScrollMode.Default &&
                host.Resize.SetBottomSheetDetent(sheet.Modal.DetentIndex + (upward ? 1 : -1)))
            {
                return;
            }

            if (!upward)
            {
                host.Input.RequestUserDismissal(sheet, ModalDismissal.Swipe, ModalDismissTrigger.Swipe);
            }
        }
    }

    internal void OnModalPointerPressed(object? sender, PointerPressedEventArgs args)
    {
        if (_host.BottomSheet is null || args.Source is not Visual source)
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

    internal void OnModalPointerReleased(object? sender, PointerReleasedEventArgs args)
    {
        if (ReferenceEquals(args.Pointer, _sheetPointer))
        {
            _sheetPointer = null;
        }

        // SplitView also listens for releases outside the pane on TopLevel.
        if (_host.BottomSheet is not null && args.Source is Visual source && GetInputRole(source) == InputRole.Backdrop)
        {
            args.Handled = true;
        }
    }

    internal void OnModalTapped(object? sender, TappedEventArgs args)
    {
        if (_host.Modals.Current is { } target && _host.Popups.Current is null && args.Source is Visual source &&
            GetInputRole(source) == InputRole.Backdrop)
        {
            args.Handled = true;
            RequestUserDismissal(target, ModalDismissal.Backdrop, ModalDismissTrigger.Backdrop);
        }
    }

    private InputRole GetInputRole(Visual source)
    {
        for (Visual? current = source; current is not null && current != _host; current = current.GetVisualParent())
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

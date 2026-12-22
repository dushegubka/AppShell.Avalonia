namespace AppShell.Avalonia.Controls.Drawers;

using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Presenters;
using global::Avalonia.Input;
using global::Avalonia.Interactivity;
using global::Avalonia.VisualTree;

internal sealed class DrawerInput
{
    private InputElement? _target;
    private IPointer? _contact;
    private DrawerPage? _owner;
    private Rect _tapArea;

    internal void Attach(DrawerPage drawer)
    {
        drawer.AddHandler(InputElement.ScrollGestureEvent, OnScrollBoundary);
        drawer.AddHandler(InputElement.PointerPressedEvent, OnBackdropPressed, RoutingStrategies.Tunnel);
        drawer.AddHandler(InputElement.PointerReleasedEvent, OnBackdropReleased, RoutingStrategies.Tunnel);
    }

    internal void Detach(DrawerPage drawer)
    {
        drawer.RemoveHandler(InputElement.ScrollGestureEvent, OnScrollBoundary);
        drawer.RemoveHandler(InputElement.PointerPressedEvent, OnBackdropPressed);
        drawer.RemoveHandler(InputElement.PointerReleasedEvent, OnBackdropReleased);
        if (_owner == drawer)
        {
            Cancel();
        }
    }

    private static bool IsBackdrop(object? sender, RoutedEventArgs args) =>
        args.Source is Decorator { Name: "PART_Backdrop" } backdrop && backdrop.TemplatedParent == sender;

    private void OnBackdropPressed(object? sender, PointerPressedEventArgs args)
    {
        if (sender is DrawerPage drawer && IsBackdrop(drawer, args))
        {
            Press(drawer, args);
        }
    }

    private void OnBackdropReleased(object? sender, PointerReleasedEventArgs args)
    {
        if (sender is DrawerPage drawer && IsBackdrop(drawer, args))
        {
            Release(drawer, args);
        }
    }

    internal void Press(DrawerPage? drawer, PointerPressedEventArgs args)
    {
        // DrawerPage closes on press. Native Tapped skips the second tap after a veto.
        args.Handled = true;
        args.PreventGestureRecognition();
        if (drawer is null || args.Properties.PointerUpdateKind != PointerUpdateKind.LeftButtonPressed ||
            args.Source is not InputElement target)
        {
            return;
        }

        if (_contact is not null)
        {
            Cancel();
            return;
        }

        var slop = drawer.GetPlatformSettings()?.GetTapSize(args.Pointer.Type) ?? new Size(4, 4);
        _tapArea = new Rect(args.GetPosition(null), default(Size)).Inflate(new Thickness(slop.Width, slop.Height));
        _contact = args.Pointer;
        _owner = drawer;
        _target = target;
        target.PointerMoved += OnMove;
        target.PointerCaptureLost += OnLost;
    }

    internal void Release(DrawerPage? drawer, PointerReleasedEventArgs args)
    {
        // SplitView observes releases at window level even when the press was consumed.
        args.Handled = true;
        var close = drawer is not null && drawer == _owner && _contact == args.Pointer &&
                    args.InitialPressMouseButton == MouseButton.Left && _tapArea.Contains(args.GetPosition(null));
        Cancel();
        if (close)
        {
            drawer!.SetCurrentValue(DrawerPage.IsOpenProperty, false);
        }
    }

    private void OnMove(object? sender, PointerEventArgs args)
    {
        if (_contact == args.Pointer && !_tapArea.Contains(args.GetPosition(null)))
        {
            Cancel();
        }
    }

    private void OnLost(object? sender, PointerCaptureLostEventArgs args)
    {
        if (_contact == args.Pointer)
        {
            Cancel();
        }
    }

    internal void Cancel()
    {
        if (_target is not null)
        {
            _target.PointerMoved -= OnMove;
            _target.PointerCaptureLost -= OnLost;
            _target = null;
        }

        _owner = null;
        _contact = null;
    }

    private static void OnScrollBoundary(object? sender, ScrollGestureEventArgs args)
    {
        // Only unconsumed gestures reach the drawer. The recognizer adjusts the initial
        // delta for its drag threshold, so use the drawer's swipe axis even for small steps.
        if (sender is not DrawerPage { IsOpen: true, IsGestureEnabled: true } drawer ||
            args.Source is not ScrollContentPresenter presenter)
        {
            return;
        }

        var canScroll = drawer.DrawerPlacement is DrawerPlacement.Top or DrawerPlacement.Bottom
            ? presenter.CanVerticallyScroll && presenter.Extent.Height > presenter.Viewport.Height
            : presenter.CanHorizontallyScroll && presenter.Extent.Width > presenter.Viewport.Width;
        if (canScroll)
        {
            args.Handled = true;
            args.ShouldEndScrollGesture = true;
        }
    }
}

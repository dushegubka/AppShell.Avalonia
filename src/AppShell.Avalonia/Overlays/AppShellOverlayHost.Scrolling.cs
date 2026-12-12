namespace AppShell.Avalonia.Overlays;

using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Presenters;
using global::Avalonia.Input;
using global::Avalonia.VisualTree;

public sealed partial class AppShellOverlayHost
{
    public static readonly StyledProperty<BottomSheetScrollMode> BottomSheetScrollModeProperty =
        AvaloniaProperty.Register<AppShellOverlayHost, BottomSheetScrollMode>(nameof(BottomSheetScrollMode));

    public static readonly AttachedProperty<bool> IsSheetScrollProperty =
        AvaloniaProperty.RegisterAttached<AppShellOverlayHost, ScrollViewer, bool>("IsSheetScroll", inherits: true);

    private int? _consumedScroll;
    private int? _contentScroll;

    public BottomSheetScrollMode BottomSheetScrollMode
    {
        get => GetValue(BottomSheetScrollModeProperty);
        set => SetValue(BottomSheetScrollModeProperty, value);
    }

    public static bool GetIsSheetScroll(ScrollViewer viewer) => viewer.GetValue(IsSheetScrollProperty);

    public static void SetIsSheetScroll(ScrollViewer viewer, bool value) =>
        viewer.SetValue(IsSheetScrollProperty, value);

    private static void OnSheetScroll(ScrollContentPresenter presenter, ScrollGestureEventArgs args)
    {
        if (presenter.TemplatedParent is not ScrollViewer scroll || !GetIsSheetScroll(scroll) ||
            !ReferenceEquals(args.Source, presenter) || Math.Abs(args.Delta.Y) <= Math.Abs(args.Delta.X) ||
            presenter.FindAncestorOfType<AppShellOverlayHost>() is not { BottomSheet.Detents: not null } host ||
            host.BottomSheetScrollMode is BottomSheetScrollMode.Default or BottomSheetScrollMode.HandleOnly)
        {
            return;
        }

        // A gesture that resized the sheet must not scroll the list or skip another stop during inertia.
        if (host._consumedScroll == args.Id)
        {
            args.Handled = true;
            args.ShouldEndScrollGesture = true;
            return;
        }

        // A list that started scrolling keeps the gesture through its inertial phase.
        if (host._contentScroll == args.Id)
        {
            return;
        }

        var upward = args.Delta.Y > 0;
        var canScroll = upward
            ? presenter.Offset.Y + presenter.Viewport.Height < presenter.Extent.Height
            : presenter.Offset.Y > 0;
        if (canScroll && (!upward || host.BottomSheetScrollMode == BottomSheetScrollMode.ScrollFirst))
        {
            host._contentScroll = args.Id;
            return;
        }

        if (host.SetBottomSheetDetent(host.BottomSheet.DetentIndex + (upward ? 1 : -1)))
        {
            host._sheetPointer = null;
            host._consumedScroll = args.Id;
            args.Handled = true;
            args.ShouldEndScrollGesture = true;
        }
    }
}

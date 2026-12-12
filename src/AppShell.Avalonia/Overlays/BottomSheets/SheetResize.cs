namespace AppShell.Avalonia.Overlays.BottomSheets;

using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Presenters;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Data;
using global::Avalonia.Input;
using global::Avalonia.Styling;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Overlays.Hosting;

internal sealed class SheetResize
{
    private IDisposable? _sheetLengthOverride;
    private OverlayPresentation? _sheetDragPresentation;
    private double _sheetDragHeight;
    private double _sheetDragStart;
    private double _sheetDragPointerY;
    private int? _consumedScroll;
    private int? _contentScroll;

    private readonly AppShellOverlayHost _host;

    internal SheetResize(AppShellOverlayHost host)
    {
        _host = host;
    }

    internal void RefreshSheetMeasure()
    {
        if (_host.Drawer.BottomSheetDrawer is not { } drawer || _host.BottomSheet is not { Detents: null })
        {
            return;
        }

        if (_host.BottomSheetSizing == BottomSheetSizing.Fixed)
        {
            ClearSheetDetent();
        }

        drawer.GetVisualDescendants().OfType<BottomSheetMeasure>().FirstOrDefault()?.InvalidateMeasure();
    }

    internal void ApplyMeasuredHeight(DrawerPage drawer, OverlayPresentation sheet, double height)
    {
        if (_host.BottomSheetSizing == BottomSheetSizing.Content &&
            ReferenceEquals(drawer, _host.Drawer.BottomSheetDrawer) &&
            ReferenceEquals(sheet, _host.BottomSheet) && sheet.Detents is null && height > 0 &&
            drawer.Bounds.Height > 0)
        {
            SetSheetLength(drawer, Math.Min(height, Math.Min(_host.MaxBottomSheetHeight, drawer.Bounds.Height)));
        }
    }

    internal bool SetBottomSheetDetent(int index)
    {
        if (_host.BottomSheet is not { Detents: { } detents } sheet ||
            _host.Drawer.BottomSheetDrawer is not { } drawer ||
            index < 0 || index >= detents.Fractions.Count)
        {
            return false;
        }

        sheet.DetentIndex = index;
        ApplySheetDetent(drawer, sheet);
        return true;
    }

    internal void ApplySheetDetent(DrawerPage drawer, OverlayPresentation sheet)
    {
        if (!ReferenceEquals(_sheetDragPresentation, sheet))
        {
            _sheetDragPresentation = null;
        }

        if (sheet.Detents is not { } detents)
        {
            ClearSheetDetent();
            return;
        }

        SetSheetLength(drawer, drawer.Bounds.Height * detents.Fractions[sheet.DetentIndex]);
    }

    private void SetSheetLength(DrawerPage drawer, double height)
    {
        if (_sheetLengthOverride is not null && drawer.DrawerLength == height)
        {
            return;
        }

        _sheetLengthOverride?.Dispose();
        _sheetLengthOverride = drawer.SetValue(DrawerPage.DrawerLengthProperty, height, BindingPriority.Animation);
    }

    internal void ClearSheetDetent()
    {
        _sheetDragPresentation = null;
        _sheetLengthOverride?.Dispose();
        _sheetLengthOverride = null;
    }

    private bool IsSheetHandle(object? source) =>
        source is Thumb thumb && AppShellOverlayHost.GetIsBottomSheetResizeHandle(thumb) &&
        _host.Drawer.BottomSheetDrawer is { } drawer &&
        thumb.GetVisualAncestors().Contains(drawer);

    internal void OnSheetDragStarted(object? sender, VectorEventArgs args)
    {
        if (IsSheetHandle(args.Source) && args.Source is Thumb thumb &&
            _host.BottomSheet is { Detents: not null } sheet && _host.Drawer.BottomSheetDrawer is { } drawer &&
            thumb.TranslatePoint(default, drawer) is { } origin)
        {
            _sheetDragPresentation = sheet;
            _sheetDragHeight = drawer.DrawerLength;
            _sheetDragPointerY = args.Vector.Y;
            _sheetDragStart = origin.Y + _sheetDragPointerY;
            args.Handled = true;
        }
    }

    internal void OnSheetDragDelta(object? sender, VectorEventArgs args)
    {
        if (TryGetDraggedHeight(args, completed: false, out var drawer, out var detents, out var height))
        {
            SetSheetLength(drawer, Math.Clamp(height, drawer.Bounds.Height * detents.Fractions[0],
                drawer.Bounds.Height * detents.Fractions[^1]));
            args.Handled = true;
        }
    }

    internal void OnSheetDragCompleted(object? sender, VectorEventArgs args)
    {
        if (!TryGetDraggedHeight(args, completed: true, out var drawer, out var detents, out var height))
        {
            return;
        }

        _sheetDragPresentation = null;
        var index = 0;
        var distance = double.PositiveInfinity;
        for (var candidate = 0; candidate < detents.Fractions.Count; candidate++)
        {
            var next = Math.Abs(height - drawer.Bounds.Height * detents.Fractions[candidate]);
            if (next < distance)
            {
                distance = next;
                index = candidate;
            }
        }

        SetBottomSheetDetent(index);
        args.Handled = true;
    }

    private bool TryGetDraggedHeight(VectorEventArgs args, bool completed, out DrawerPage drawer,
        out BottomSheetDetents detents, out double height)
    {
        drawer = null!;
        detents = null!;
        height = 0;
        if (!IsSheetHandle(args.Source) || args.Source is not Thumb thumb ||
            _sheetDragPresentation is not { Detents: { } activeDetents } sheet ||
            !ReferenceEquals(_host.BottomSheet, sheet) ||
            _host.Drawer.BottomSheetDrawer is not { } activeDrawer || thumb.TranslatePoint(default, activeDrawer) is not
                { } origin)
        {
            return false;
        }

        drawer = activeDrawer;
        detents = activeDetents;
        // A delta is relative to Thumb's original pointer position. Completion reports a position in the Thumb.
        var pointerY = args.Vector.Y + (completed ? 0 : _sheetDragPointerY);
        height = _sheetDragHeight + _sheetDragStart - origin.Y - pointerY;
        return true;
    }

    internal void OnSheetResizeKeyDown(object? sender, KeyEventArgs args)
    {
        if (!IsSheetHandle(args.Source) || _host.BottomSheet is not { } sheet)
        {
            return;
        }

        args.Handled = args.Key switch
        {
            Key.Up => SetBottomSheetDetent(sheet.DetentIndex + 1),
            Key.Down => SetBottomSheetDetent(sheet.DetentIndex - 1),
            _ => false
        } || args.Handled;
    }

    internal static void OnSheetScroll(ScrollContentPresenter presenter, ScrollGestureEventArgs args)
    {
        if (presenter.TemplatedParent is not ScrollViewer scroll || !AppShellOverlayHost.GetIsSheetScroll(scroll) ||
            !ReferenceEquals(args.Source, presenter) || Math.Abs(args.Delta.Y) <= Math.Abs(args.Delta.X) ||
            presenter.FindAncestorOfType<AppShellOverlayHost>() is not { BottomSheet.Detents: not null } host ||
            host.BottomSheetScrollMode is BottomSheetScrollMode.Default or BottomSheetScrollMode.HandleOnly)
        {
            return;
        }

        // A gesture that resized the sheet must not scroll the list or skip another stop during inertia.
        if (host.Resize._consumedScroll == args.Id)
        {
            args.Handled = true;
            args.ShouldEndScrollGesture = true;
            return;
        }

        // A list that started scrolling keeps the gesture through its inertial phase.
        if (host.Resize._contentScroll == args.Id)
        {
            return;
        }

        var upward = args.Delta.Y > 0;
        var canScroll = upward
            ? presenter.Offset.Y + presenter.Viewport.Height < presenter.Extent.Height
            : presenter.Offset.Y > 0;
        if (canScroll && (!upward || host.BottomSheetScrollMode == BottomSheetScrollMode.ScrollFirst))
        {
            host.Resize._contentScroll = args.Id;
            return;
        }

        if (host.Resize.SetBottomSheetDetent(host.BottomSheet.DetentIndex + (upward ? 1 : -1)))
        {
            host.Input.CancelSheetPointer();
            host.Resize._consumedScroll = args.Id;
            args.Handled = true;
            args.ShouldEndScrollGesture = true;
        }
    }
}

namespace AppShell.Avalonia.Overlays;

using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Data;
using global::Avalonia.Input;
using global::Avalonia.VisualTree;

public sealed partial class AppShellOverlayHost
{
    public static readonly AttachedProperty<bool> IsBottomSheetResizeHandleProperty =
        AvaloniaProperty.RegisterAttached<AppShellOverlayHost, Thumb, bool>("IsBottomSheetResizeHandle");

    private IDisposable? _sheetLengthOverride;
    private OverlayPresentation? _sheetDragPresentation;
    private double _sheetDragHeight;
    private double _sheetDragStart;
    private double _sheetDragPointerY;

    public static bool GetIsBottomSheetResizeHandle(Thumb thumb) => thumb.GetValue(IsBottomSheetResizeHandleProperty);

    public static void SetIsBottomSheetResizeHandle(Thumb thumb, bool value) =>
        thumb.SetValue(IsBottomSheetResizeHandleProperty, value);

    internal bool SetBottomSheetDetent(int index)
    {
        if (BottomSheet is not { Detents: { } detents } sheet || _bottomSheetDrawer is not { } drawer ||
            index < 0 || index >= detents.Fractions.Count)
        {
            return false;
        }

        sheet.DetentIndex = index;
        ApplySheetDetent(drawer, sheet);
        return true;
    }

    private void ApplySheetDetent(DrawerPage drawer, OverlayPresentation sheet)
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

    private void ClearSheetDetent()
    {
        _sheetDragPresentation = null;
        _sheetLengthOverride?.Dispose();
        _sheetLengthOverride = null;
    }

    private bool IsSheetHandle(object? source) =>
        source is Thumb thumb && GetIsBottomSheetResizeHandle(thumb) && _bottomSheetDrawer is { } drawer &&
        thumb.GetVisualAncestors().Contains(drawer);

    private void OnSheetDragStarted(object? sender, VectorEventArgs args)
    {
        if (IsSheetHandle(args.Source) && args.Source is Thumb thumb &&
            BottomSheet is { Detents: not null } sheet && _bottomSheetDrawer is { } drawer &&
            thumb.TranslatePoint(default, drawer) is { } origin)
        {
            _sheetDragPresentation = sheet;
            _sheetDragHeight = drawer.DrawerLength;
            _sheetDragPointerY = args.Vector.Y;
            _sheetDragStart = origin.Y + _sheetDragPointerY;
            args.Handled = true;
        }
    }

    private void OnSheetDragDelta(object? sender, VectorEventArgs args)
    {
        if (TryGetDraggedHeight(args, completed: false, out var drawer, out var detents, out var height))
        {
            SetSheetLength(drawer, Math.Clamp(height, drawer.Bounds.Height * detents.Fractions[0],
                drawer.Bounds.Height * detents.Fractions[^1]));
            args.Handled = true;
        }
    }

    private void OnSheetDragCompleted(object? sender, VectorEventArgs args)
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
            !ReferenceEquals(BottomSheet, sheet) ||
            _bottomSheetDrawer is not { } activeDrawer || thumb.TranslatePoint(default, activeDrawer) is not { } origin)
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

    private void OnSheetResizeKeyDown(object? sender, KeyEventArgs args)
    {
        if (!IsSheetHandle(args.Source) || BottomSheet is not { } sheet)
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
}

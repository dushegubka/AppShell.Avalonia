namespace AppShell.Avalonia.Overlays.BottomSheets;

using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Presenters;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Data;
using global::Avalonia.Input;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Overlays.Dismissal;
using global::AppShell.Avalonia.Overlays.Hosting;

internal sealed class SheetResize
{
    private const double DismissDistance = 64;
    private const string DraggingClass = "sheet-dragging";

    private IDisposable? _sheetLengthOverride;
    private IPointer? _contact;
    private bool _released;
    private Thumb? _handle;
    private IDisposable? _handleInput;
    private int _lengthVersion;
    private double _minimumDetentHeight;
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

    internal bool IsDragging => _sheetDragPresentation is not null;

    internal void BeginContact(IPointer pointer) => _contact = pointer;

    internal bool ReleaseContact(IPointer pointer)
    {
        if (!ReferenceEquals(_contact, pointer))
        {
            return false;
        }

        _released = true;
        return true;
    }

    private void EndDrag()
    {
        if (IsDragging)
        {
            _sheetDragPresentation = null;
            _handle!.DetachedFromVisualTree -= OnHandleDetached;
            _handle = null;
            _host.Drawer.BottomSheetDrawer?.Classes.Remove(DraggingClass);
            _handleInput?.Dispose();
            _handleInput = null;
        }

        _contact = null;
        _released = false;
    }

    private void OnHandleDetached(object? sender, VisualTreeAttachmentEventArgs args)
    {
        if (_sheetDragPresentation is { } sheet && ReferenceEquals(sheet, _host.BottomSheet) &&
            _host.Drawer.BottomSheetDrawer is { } drawer)
        {
            FinishDrag(drawer, sheet, _sheetDragHeight, cancelled: true);
        }
        else
        {
            EndDrag();
        }
    }

    internal bool SetBottomSheetDetent(int index)
    {
        if (_host.BottomSheet is not { Modal.Detents: { } detents } sheet ||
            _host.Drawer.BottomSheetDrawer is not { } drawer ||
            index < 0 || index >= detents.Fractions.Count)
        {
            return false;
        }

        sheet.Modal.DetentIndex = index;
        ApplySheetDetent(drawer, sheet);
        return true;
    }

    internal void MeasureDetentHandle(DrawerPage drawer, OverlayPresentation sheet)
    {
        if (sheet.Modal.Detents is null)
        {
            return;
        }

        // Measure once after the template is arranged. Dragging and snapping reuse
        // the grip and surface dimensions without walking the visual tree.
        var grip = drawer.GetVisualDescendants().OfType<Thumb>()
            .FirstOrDefault(AppShellOverlayHost.GetIsBottomSheetResizeHandle);
        var surface = grip?.GetVisualAncestors().OfType<Border>().FirstOrDefault(Modal.GetIsSurface);
        var padding = surface?.Padding ?? default;
        _minimumDetentHeight = (grip?.Bounds.Height ?? 0) + padding.Top + padding.Bottom;
        ApplySheetDetent(drawer, sheet);
    }

    private double DetentHeight(DrawerPage drawer, double fraction) =>
        Math.Min(drawer.Bounds.Height, Math.Max(_minimumDetentHeight, drawer.Bounds.Height * fraction));

    internal void ApplySheetDetent(DrawerPage drawer, OverlayPresentation sheet)
    {
        EndDrag();

        if (sheet.Modal.Detents is not { } detents)
        {
            ClearSheetDetent();
            return;
        }

        SetSheetLength(drawer, DetentHeight(drawer, detents.Fractions[sheet.Modal.DetentIndex]));
    }

    internal void SetSheetLength(DrawerPage drawer, double height)
    {
        if (_sheetLengthOverride is not null && drawer.DrawerLength.Equals(height))
        {
            return;
        }

        // A synchronous DrawerLength notification can close this sheet or resize its successor.
        var version = ++_lengthVersion;
        var next = drawer.SetValue(DrawerPage.DrawerLengthProperty, height, BindingPriority.Animation);
        if (version != _lengthVersion)
        {
            next?.Dispose();
            return;
        }

        var previous = _sheetLengthOverride;
        _sheetLengthOverride = next;
        previous?.Dispose();
    }

    internal void ClearSheetDetent()
    {
        EndDrag();
        _minimumDetentHeight = 0;
        _lengthVersion++;
        var previous = _sheetLengthOverride;
        _sheetLengthOverride = null;
        previous?.Dispose();
    }

    private bool IsSheetHandle(object? source) =>
        source is Thumb thumb && AppShellOverlayHost.GetIsBottomSheetResizeHandle(thumb) &&
        _host.Drawer.BottomSheetDrawer is { } drawer &&
        thumb.GetVisualAncestors().Contains(drawer);

    internal void OnSheetDragStarted(object? sender, VectorEventArgs args)
    {
        if (IsSheetHandle(args.Source) && args.Source is Thumb thumb &&
            _host.BottomSheet is { } sheet && _host.Drawer.BottomSheetDrawer is { } drawer &&
            thumb.TranslatePoint(default, drawer) is { } origin)
        {
            _released = false;
            _sheetDragPresentation = sheet;
            _handle = thumb;
            thumb.DetachedFromVisualTree += OnHandleDetached;
            // The first contact already has capture. Keep a second finger out of Thumb's one drag state.
            _handleInput = thumb.SetValue(InputElement.IsHitTestVisibleProperty, false, BindingPriority.Animation);
            drawer.Classes.Add(DraggingClass);
            _sheetDragHeight = drawer.DrawerLength;
            _sheetDragPointerY = args.Vector.Y;
            _sheetDragStart = origin.Y + _sheetDragPointerY;
            args.Handled = true;
        }
    }

    internal void OnSheetDragDelta(object? sender, VectorEventArgs args)
    {
        if (TryGetDraggedHeight(args, completed: false, out var drawer, out var height))
        {
            var detents = _sheetDragPresentation!.Modal.Detents;
            var max = detents is null ? _host.Drawer.HeightLimit : DetentHeight(drawer, detents.Fractions[^1]);
            var minimum = Math.Max(_handle!.Bounds.Height, _minimumDetentHeight);
            SetSheetLength(drawer, Math.Clamp(height, Math.Min(minimum, max), max));
            args.Handled = true;
        }
    }

    internal void OnSheetDragCompleted(object? sender, VectorEventArgs args)
    {
        if (!TryGetDraggedHeight(args, completed: true, out var drawer, out var height))
        {
            return;
        }

        args.Handled = true;
        // Thumb also raises DragCompleted when it loses capture.
        FinishDrag(drawer, _sheetDragPresentation!, height, _contact is not null && !_released);
    }

    private void FinishDrag(DrawerPage drawer, OverlayPresentation sheet, double height, bool cancelled)
    {
        var detents = sheet.Modal.Detents;
        var minimum = detents is null ? _sheetDragHeight : DetentHeight(drawer, detents.Fractions[0]);
        var dismiss = !cancelled && _released && minimum - height >= DismissDistance;
        EndDrag();

        if (cancelled && detents is not null)
        {
            ApplySheetDetent(drawer, sheet);
        }
        else if (detents is not null)
        {
            var index = 0;
            var distance = double.PositiveInfinity;
            for (var candidate = 0; candidate < detents.Fractions.Count; candidate++)
            {
                var next = Math.Abs(height - DetentHeight(drawer, detents.Fractions[candidate]));
                if (next < distance)
                {
                    distance = next;
                    index = candidate;
                }
            }

            SetBottomSheetDetent(index);
        }
        else if (_host.BottomSheetSizing == BottomSheetSizing.Content)
        {
            SetSheetLength(drawer, _sheetDragHeight);
            _host.Drawer.ScheduleHeight();
        }
        else
        {
            ClearSheetDetent();
        }

        if (dismiss)
        {
            _host.Input.RequestUserDismissal(sheet, ModalDismissal.Swipe, ModalDismissTrigger.Swipe);
        }
    }

    private bool TryGetDraggedHeight(VectorEventArgs args, bool completed, out DrawerPage drawer,
        out double height)
    {
        drawer = null!;
        height = 0;
        if (_handle is not { } thumb || !ReferenceEquals(thumb, args.Source) ||
            _sheetDragPresentation is null || !ReferenceEquals(_host.BottomSheet, _sheetDragPresentation) ||
            _host.Drawer.BottomSheetDrawer is not { } activeDrawer ||
            thumb.TranslatePoint(default, activeDrawer) is not { } origin)
        {
            return false;
        }

        drawer = activeDrawer;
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
            Key.Up => SetBottomSheetDetent(sheet.Modal.DetentIndex + 1),
            Key.Down => SetBottomSheetDetent(sheet.Modal.DetentIndex - 1),
            _ => false
        } || args.Handled;
    }

    internal static void OnSheetScroll(ScrollContentPresenter presenter, ScrollGestureEventArgs args)
    {
        if (presenter.TemplatedParent is not ScrollViewer scroll || !AppShellOverlayHost.GetIsSheetScroll(scroll) ||
            !ReferenceEquals(args.Source, presenter) || Math.Abs(args.Delta.Y) <= Math.Abs(args.Delta.X) ||
            presenter.FindAncestorOfType<AppShellOverlayHost>() is not { BottomSheet.Modal.Detents: not null } host ||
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

        if (host.Resize.SetBottomSheetDetent(host.BottomSheet.Modal.DetentIndex + (upward ? 1 : -1)))
        {
            host.Resize._consumedScroll = args.Id;
            args.Handled = true;
            args.ShouldEndScrollGesture = true;
        }
    }
}

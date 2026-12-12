namespace AppShell.Avalonia.Overlays.BottomSheets;

using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Overlays.Hosting;

/// <summary>Measures the complete sheet, including template chrome, independently of its animated height.</summary>
public sealed class BottomSheetMeasure : Decorator
{
    private AppShellOverlayHost? _host;
    private DrawerPage? _drawer;
    private bool _pending;
    private double _height;

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _host = this.FindAncestorOfType<AppShellOverlayHost>();
        _drawer = this.FindAncestorOfType<DrawerPage>();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        _host = null;
        _drawer = null;
        base.OnDetachedFromVisualTree(e);
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        if (_host is not { BottomSheetSizing: BottomSheetSizing.Content, BottomSheet.Detents: null } host ||
            _drawer is not { Bounds.Height: > 0 } drawer || !ReferenceEquals(host.BottomSheet, DataContext))
        {
            return base.MeasureOverride(availableSize);
        }

        var limit = Math.Min(host.MaxBottomSheetHeight, drawer.Bounds.Height);
        var desired = base.MeasureOverride(new Size(availableSize.Width, limit));
        _height = Math.Min(limit, desired.Height);
        if (!_pending && _height > 0 && Math.Abs(drawer.DrawerLength - _height) > 0.01)
        {
            _pending = true;
            Dispatcher.UIThread.Post(ApplyHeight, DispatcherPriority.Loaded);
        }

        return desired;
    }

    private void ApplyHeight()
    {
        _pending = false;
        if (_host is not null && _drawer is not null && DataContext is OverlayPresentation sheet)
        {
            _host.Resize.ApplyMeasuredHeight(_drawer, sheet, _height);
        }
    }
}

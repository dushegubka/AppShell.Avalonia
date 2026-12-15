namespace AppShell.Avalonia.Meridian.Controls;

using global::Avalonia.Controls;

public sealed partial class ApronMap : UserControl
{
    public ApronMap()
    {
        InitializeComponent();
    }

    private global::Avalonia.Point? _drag;
    private global::Avalonia.Vector _offset;

    private void MapScrolled(object? sender, ScrollChangedEventArgs args)
    {
        if (args.ExtentDelta != default)
        {
            MapScroll.Offset += args.ExtentDelta / 2;
        }
    }

    private void BeginPan(object? sender, global::Avalonia.Input.PointerPressedEventArgs args)
    {
        if (!args.Handled && args.GetCurrentPoint(MapScroll).Properties.IsLeftButtonPressed)
        {
            _drag = args.GetPosition(MapScroll);
            _offset = MapScroll.Offset;
            args.Pointer.Capture(MapScroll);
        }
    }

    private void Pan(object? sender, global::Avalonia.Input.PointerEventArgs args)
    {
        if (_drag is { } origin)
        {
            MapScroll.Offset = _offset + (origin - args.GetPosition(MapScroll));
        }
    }

    private void EndPan(object? sender, global::Avalonia.Input.PointerReleasedEventArgs args)
    {
        if (_drag is not null)
        {
            _drag = null;
            args.Pointer.Capture(null);
        }
    }

    private void CancelPan(object? sender, global::Avalonia.Input.PointerCaptureLostEventArgs args) => _drag = null;
}

namespace AppShell.Avalonia.Orbita.Controls;

using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Input;
using global::Avalonia.Interactivity;
using global::Avalonia.Media;

public sealed partial class SatelliteCanvas : UserControl
{
    private readonly ScaleTransform _scale = new();
    private readonly RotateTransform _rotation = new();
    private readonly TranslateTransform _pan = new();
    private Point? _start;
    private Vector _origin;
    private bool _canPan;

    public SatelliteCanvas()
    {
        InitializeComponent();
        ObjectView.RenderTransform = new TransformGroup { Children = { _scale, _rotation, _pan } };
    }

    private void Rotate(object? sender, RoutedEventArgs args) => _rotation.Angle = (_rotation.Angle + 15) % 360;

    private void ChangeView(object? sender, RoutedEventArgs args) =>
        _rotation.Angle = Math.Abs(_rotation.Angle - 28) < 0.01 ? 0 : 28;

    private void ZoomOut(object? sender, RoutedEventArgs args) => Zoom(1 / 1.2);

    private void ZoomIn(object? sender, RoutedEventArgs args) => Zoom(1.2);

    private void Zoom(double factor)
    {
        _scale.ScaleX = Math.Clamp(_scale.ScaleX * factor, 0.65, 2.8);
        _scale.ScaleY = _scale.ScaleX;
    }

    private void ResetView(object? sender, RoutedEventArgs args)
    {
        _scale.ScaleX = 1;
        _scale.ScaleY = 1;
        _rotation.Angle = 0;
        _pan.X = 0;
        _pan.Y = 0;
        SetPan(false);
    }

    private void Pan(object? sender, RoutedEventArgs args) => SetPan(!_canPan);

    private void SetPan(bool enabled)
    {
        _canPan = enabled;
        ToolPan.Background = enabled ? Brushes.DimGray : Brushes.Transparent;
        Viewport.Cursor = enabled ? new Cursor(StandardCursorType.SizeAll) : Cursor.Default;
        ObjectView.IsHitTestVisible = !enabled;
    }

    private void BeginDrag(object? sender, PointerPressedEventArgs args)
    {
        if (!_canPan)
        {
            return;
        }

        _start = args.GetPosition(Viewport);
        _origin = new Vector(_pan.X, _pan.Y);
        args.Pointer.Capture(Viewport);
        args.Handled = true;
    }

    private void Drag(object? sender, PointerEventArgs args)
    {
        if (_start is not { } start)
        {
            return;
        }

        var offset = args.GetPosition(Viewport) - start;
        _pan.X = Math.Clamp(_origin.X + offset.X, -Viewport.Bounds.Width / 2, Viewport.Bounds.Width / 2);
        _pan.Y = Math.Clamp(_origin.Y + offset.Y, -Viewport.Bounds.Height / 2, Viewport.Bounds.Height / 2);
    }

    private void EndDrag(object? sender, PointerReleasedEventArgs args)
    {
        if (_start.HasValue)
        {
            _start = null;
            args.Pointer.Capture(null);
        }
    }

    private void LostDrag(object? sender, PointerCaptureLostEventArgs args) => _start = null;
}

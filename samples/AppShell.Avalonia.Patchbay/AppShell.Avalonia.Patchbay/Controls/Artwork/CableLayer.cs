namespace AppShell.Avalonia.Patchbay.Controls.Artwork;

using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Input;
using global::Avalonia.Media;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Patchbay.Inventory;
using global::AppShell.Avalonia.Patchbay.Planning;
using global::AppShell.Avalonia.Patchbay.ViewModels;
using global::AppShell.Avalonia.Patchbay.ViewModels.Racks;
using global::AppShell.Avalonia.Patchbay.ViewModels.Tools;
using Path = global::Avalonia.Controls.Shapes.Path;

internal sealed class CableLayer
{
    private static readonly IBrush _shadow = Brush.Parse("#D5040609");
    private static readonly Cursor _hand = new(StandardCursorType.Hand);
    private readonly Canvas _canvas;
    private readonly Dictionary<PortId, (Point Tip, double Pitch)> _ends = [];
    private Path? _tail;
    private Point _origin;

    public CableLayer(Canvas canvas)
    {
        _canvas = canvas;
    }

    public void Render(MainViewModel desk, RackPane left, RackPane right)
    {
        _canvas.Children.Clear();
        _ends.Clear();
        _tail = null;
        if (!desk.ShowCables)
        {
            return;
        }

        Collect(left);
        Collect(right);
        var chosen = desk.Board.Info.Line;
        var center = left.Bounds.Right + (right.Bounds.Left - left.Bounds.Right) / 2;
        if (!desk.Isolate)
        {
            foreach (var line in desk.Board.Lines)
            {
                if (line != chosen)
                {
                    Route(desk, line, center, false);
                }
            }
        }

        if (chosen is not null)
        {
            Route(desk, chosen, center, true);
        }

        if (desk.Board.Active is { } active && _ends.TryGetValue(active.Source, out var source))
        {
            _origin = source.Tip;
            _tail = new Path
            {
                Stroke = FiberBrush.For(active.Jacket),
                StrokeThickness = 2,
                StrokeDashArray = [4, 3],
                IsHitTestVisible = false
            };
            _canvas.Children.Add(_tail);
        }
    }

    private void Route(MainViewModel desk, Fiber line, double center, bool selected)
    {
        var hasA = _ends.TryGetValue(line.A, out var first);
        var hasB = _ends.TryGetValue(line.B, out var second);
        if (!hasA || !hasB)
        {
            if (desk.Compact && (hasA || hasB))
            {
                var end = hasA ? first : second;
                DrawExit(line, selected, end.Tip, end.Pitch, desk.RightActive);
            }

            return;
        }

        var a = first.Tip;
        var b = second.Tip;
        var from = a.X <= b.X ? first : second;
        var to = a.X <= b.X ? second : first;
        var local = line.A.Rack == line.B.Rack && line.A.Rear == line.B.Rear;
        var lane = center + (line.Id % 7 - 3) * 9;
        var curve = Curve(from.Tip, to.Tip, lane, local, from.Pitch, to.Pitch);
        var brush = FiberBrush.For(line.Jacket);
        if (selected)
        {
            Add(curve, brush, 13, 0.18);
        }

        Add(curve, _shadow, selected ? 8 : 6, 1);
        var wire = Add(curve, brush, selected ? 5 : 3.5, selected ? 1 : 0.88);
        if (desk.Board.Describe(line.A).IsPlanned)
        {
            wire.StrokeDashArray = [4, 2];
        }

        var hit = Add(curve, Brushes.Transparent, 11, 1);
        hit.IsHitTestVisible = !desk.Board.Picking;
        hit.Cursor = _hand;
        ToolTip.SetTip(hit, line.Label);
        hit.PointerPressed += (_, e) =>
        {
            desk.Focus(desk.Left.Displays(line.A) ? desk.Left : desk.Right);
            desk.Board.Select(line.A);
            desk.ShowCommand.Execute(SideTool.Inspector);
            e.Handled = true;
        };

        if (selected && !local)
        {
            var tag = new Border
            {
                Background = _shadow,
                BorderBrush = brush,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(5),
                Padding = new Thickness(9, 4),
                Child = new TextBlock
                    { Text = line.Label, FontSize = 12, Foreground = brush, FontWeight = FontWeight.SemiBold },
                IsHitTestVisible = false
            };
            Canvas.SetLeft(tag, center - 34);
            Canvas.SetTop(tag, (a.Y + b.Y) / 2 + 5);
            _canvas.Children.Add(tag);
        }
    }

    private void DrawExit(Fiber line, bool selected, Point tip, double pitch, bool towardLeft)
    {
        var target = towardLeft ? 0 : _canvas.Bounds.Width;
        var bend = towardLeft ? -12 : 12;
        var geometry = new StreamGeometry();
        using (var context = geometry.Open())
        {
            context.BeginFigure(tip, false);
            context.CubicBezierTo(new Point(tip.X, tip.Y + pitch), new Point(tip.X + bend, tip.Y + pitch),
                new Point(target, tip.Y + pitch));
            context.EndFigure(false);
        }

        Add(geometry, _shadow, selected ? 6 : 3.5, 1);
        Add(geometry, FiberBrush.For(line.Jacket), selected ? 3.6 : 1.8, selected ? 1 : 0.72);
    }

    private void Collect(RackPane rack)
    {
        if (!rack.IsVisible || rack.DataContext is not RackPaneViewModel { HasPage: false })
        {
            return;
        }

        foreach (var button in rack.GetVisualDescendants().OfType<Button>())
        {
            if (button.DataContext is PortViewModel port && button.Bounds.Width > 0 &&
                button.TranslatePoint(new Point(button.Bounds.Width / 2, button.Bounds.Height - 6), _canvas) is { } end)
            {
                // The cable leaves through the clearance between two modules at every Viewbox scale.
                var top = button.TranslatePoint(new Point(0, 0), _canvas) ?? end;
                var clearance = 0.60 + (port.Id.Number % 3) * 0.10;
                _ends[port.Id] = (end, Math.Max(1, (end.Y - top.Y) * clearance));
            }
        }
    }

    private Path Add(Geometry geometry, IBrush color, double width, double opacity)
    {
        var path = new Path
        {
            Data = geometry,
            Stroke = color,
            StrokeThickness = width,
            StrokeLineCap = PenLineCap.Round,
            Opacity = opacity,
            Stretch = Stretch.None,
            IsHitTestVisible = false
        };
        _canvas.Children.Add(path);
        return path;
    }

    private static StreamGeometry Curve(Point a, Point b, double lane, bool local, double leftLead, double rightLead)
    {
        var geometry = new StreamGeometry();
        using var path = geometry.Open();
        path.BeginFigure(a, false);
        if (local)
        {
            var depth = Math.Max(a.Y, b.Y) + 52;
            path.CubicBezierTo(new Point(a.X, depth), new Point(b.X, depth), b);
        }
        else
        {
            path.CubicBezierTo(new Point(a.X, a.Y + leftLead * 1.2), new Point(a.X + 12, a.Y + leftLead),
                new Point(lane - 60, a.Y + leftLead));
            path.CubicBezierTo(new Point(lane + 18, a.Y + leftLead), new Point(lane - 18, b.Y + rightLead),
                new Point(lane + 60, b.Y + rightLead));
            path.CubicBezierTo(new Point(b.X - 12, b.Y + rightLead), new Point(b.X, b.Y + rightLead * 1.2), b);
        }

        path.EndFigure(false);
        return geometry;
    }

    public void Follow(Point pointer)
    {
        if (_tail is null)
        {
            return;
        }

        var geometry = new StreamGeometry();
        using (var path = geometry.Open())
        {
            path.BeginFigure(_origin, false);
            path.CubicBezierTo(new Point(_origin.X, _origin.Y + 70), new Point(pointer.X, pointer.Y + 70), pointer);
            path.EndFigure(false);
        }

        _tail.Data = geometry;
    }

    public void HideTail()
    {
        if (_tail is not null)
        {
            _tail.Data = null;
        }
    }
}

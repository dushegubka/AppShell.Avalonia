namespace AppShell.Avalonia.Dispatch.Controls.Diagram;

using System.Globalization;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Media;
using global::AppShell.Avalonia.Dispatch.Operations;

internal readonly struct DiagramDrawing
{
    private const string StationsLabel = "СТАНЦИЯ";
    private readonly Control _host;
    private readonly DrawingContext _context;
    private readonly DiagramScale _scale;
    private readonly List<Rect> _occupied;

    internal DiagramDrawing(Control host, DrawingContext context, DiagramScale scale, List<Rect> occupied)
    {
        _host = host;
        _context = context;
        _scale = scale;
        _occupied = occupied;
    }

    private IBrush Brush(string key) => (IBrush)_host.FindResource(key)!;

    private IBrush Ink(TrainRun run, bool selected) => Brush(selected
        ? "Chart.Active"
        : run.Kind switch
        {
            ServiceKind.Express => "Ink.Blue",
            ServiceKind.Regional => "Ink.Mint",
            _ => "Ink.Lilac"
        });

    internal void DrawGrid(int now)
    {
        var major = new Pen(Brush("Chart.Grid"));
        var minor = new Pen(Brush("Chart.Minor"));
        var left = _scale.Left;
        var right = _scale.Right;
        var cursor = _scale.X(now);
        var cursorVisible = cursor >= left && cursor <= right;
        var step = (_scale.End - _scale.Start) switch
        {
            <= 60 => 10,
            <= 120 => 15,
            _ => 30
        };
        var muted = Brush("Shell.Muted");
        var quiet = Brush("Ink.Quiet");
        var size = _scale.Compact ? 10 : 11.5;
        Text(StationsLabel, _scale.Compact ? 9 : 16, 16, 10, quiet);
        var first = (_scale.Start + 4) / 5 * 5;
        var lastText = left - 34;
        for (var minute = first; minute < _scale.End; minute += 5)
        {
            var x = _scale.X(minute);
            var primary = minute % step == 0;
            _context.DrawLine(primary ? major : minor, new Point(x, _scale.Top - 10), new Point(x, _scale.Bottom));
            if (primary && x - lastText > 38 && x < right - 4 &&
                (!cursorVisible || Math.Abs(cursor - x) > 48))
            {
                Text(Timetable.Clock(minute), x, 16, size, muted, true);
                lastText = x;
            }
        }

        for (var index = 0; index < Timetable.Stations.Count; index++)
        {
            var y = _scale.Y(index);
            var terminal = index == 0 || index == Timetable.Stations.Count - 1;
            _context.DrawLine(major, new Point(left, y), new Point(right, y));
            Text(Timetable.Stations[index], _scale.Compact ? 9 : 16, y, _scale.Compact ? 10 : 12.5,
                terminal ? Brush("Shell.Text") : muted, bold: terminal);
            _context.DrawEllipse(terminal ? muted : quiet, null, new Point(left - 8, y), 2.3, 2.3);
        }

        if (cursorVisible)
        {
            var orange = Brush("Chart.Active");
            _context.DrawLine(new Pen(orange, 1.25, DashStyle.Dash),
                new Point(cursor, 28), new Point(cursor, _scale.Bottom + 10));
            var cx = Math.Clamp(cursor, left, Math.Max(left, right - 13));
            _context.DrawRectangle(orange, null, new Rect(cx - 24, 5, 48, 22), 6, 6);
            Text(Timetable.Clock(now), cx, 16, 11.5, Brush("Ink.Inverse"), true, true);
        }
    }

    internal void DrawTrain(TrainRun run, int now, bool selected, bool highlighted)
    {
        if (run.Arrival < _scale.Start || run.Start > _scale.End)
        {
            return;
        }

        var ink = Ink(run, selected);
        var pen = new Pen(ink, selected ? 3.2 : highlighted ? 2.6 : 1.55,
            run.Kind == ServiceKind.Freight && !highlighted ? DashStyle.Dash : null);
        var surface = Brush("Shell.Surface");
        using var clip = _context.PushClip(new Rect(_scale.Left, _scale.Top - 8, _scale.Right - _scale.Left,
            _scale.Bottom - _scale.Top + 16));
        using var opacity = _context.PushOpacity(highlighted ? 1 : 0.81);
        for (var index = 1; index < run.Stops.Count; index++)
        {
            _context.DrawLine(pen, _scale.At(run, index - 1), _scale.At(run, index));
        }

        var radius = highlighted ? 3.7 : _scale.Compact ? 1.9 : 2.6;
        for (var index = 0; index < run.Stops.Count; index++)
        {
            var p = _scale.At(run, index);
            _context.DrawEllipse(ink, null, p, radius, radius);
            _context.DrawEllipse(surface, null, p, radius * 0.5, radius * 0.5);
        }

        if (now >= run.Start && now <= run.Arrival)
        {
            var at = _scale.Along(run, now);
            var r = selected ? 6.8 : 4;
            if (selected)
            {
                using var halo = _context.PushOpacity(0.26);
                _context.DrawEllipse(ink, null, at, 13, 13);
            }

            _context.DrawEllipse(ink, new Pen(surface, 1.5), at, r, r);
            _context.DrawEllipse(Brush("Ink.White"), null, at, r * 0.42, r * 0.42);
        }
    }

    internal Rect? DrawLabel(TrainRun run, bool selected)
    {
        var first = Math.Max(_scale.Start, run.Start);
        var last = Math.Min(_scale.End, run.Arrival);
        if (last - first < 8)
        {
            return null;
        }

        var width = selected ? 48 : 36;
        var height = selected ? 21 : 18;
        var ink = Ink(run, selected);
        for (var attempt = 0; attempt < 6; attempt++)
        {
            var fraction = selected && attempt == 0 ? 0.68 : 0.10 + ((run.Number + attempt * 5) % 7) * 0.13;
            var center = _scale.Along(run, first + (int)Math.Round((last - first) * fraction));
            var bounds = new Rect(center.X - width / 2d, center.Y - height / 2d, width, height);
            if (bounds.Left < _scale.Left || bounds.Right > _scale.Right ||
                _occupied.Any(rect => rect.Intersects(bounds.Inflate(4))))
            {
                continue;
            }

            _occupied.Add(bounds);
            _context.DrawRectangle(selected ? ink : Brush("Panel.Inset"),
                selected ? null : new Pen(ink, 0.8), bounds, 4, 4);
            Text(run.Number.ToString(CultureInfo.InvariantCulture), center.X, center.Y, selected ? 12 : 10.5,
                selected ? Brush("Ink.Inverse") : ink, true, true);
            return bounds;
        }

        return null;
    }

    private void Text(string value, double x, double y, double size, IBrush ink, bool centered = false,
        bool bold = false)
    {
        var typeface = new Typeface(FontFamily.Default, weight: bold ? FontWeight.SemiBold : FontWeight.Normal);
        var text = new FormattedText(value, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, typeface, size, ink);
        _context.DrawText(text, new Point(x - (centered ? text.Width / 2 : 0), y - text.Height / 2));
    }
}

namespace AppShell.Avalonia.Dispatch.Controls.Diagram;

using global::Avalonia;
using global::AppShell.Avalonia.Dispatch.Operations;

public readonly struct DiagramScale
{
    private readonly double _minutesToPixels;
    private readonly double _rowHeight;

    public DiagramScale(Size size, int firstMinute, int span)
    {
        Compact = size.Width < 580;
        Left = Compact ? 88 : 130;
        Top = Compact ? 38 : 45;
        Right = Math.Max(Left + 1, size.Width - (Compact ? 12 : 22));
        Bottom = Math.Max(Top + 1, size.Height - 22);
        Start = firstMinute;
        End = firstMinute + span;
        _minutesToPixels = (Right - Left) / span;
        _rowHeight = (Bottom - Top) / (Timetable.Stations.Count - 1);
    }

    public bool Compact { get; }
    public double Left { get; }
    public double Right { get; }
    public double Top { get; }
    public double Bottom { get; }
    public int Start { get; }
    public int End { get; }
    public double X(int minute) => Left + (minute - Start) * _minutesToPixels;
    public double Y(int row) => Top + row * _rowHeight;
    public int MinuteAt(double x) => Start + (int)Math.Round((x - Left) / _minutesToPixels);

    public Point At(TrainRun run, int stop) =>
        new(X(run.Stops[stop].Minute), Y(run.Reverse ? run.Stops.Count - 1 - stop : stop));

    public Point Along(TrainRun run, int minute)
    {
        var index = 1;
        while (index < run.Stops.Count - 1 && run.Stops[index].Minute < minute)
        {
            index++;
        }

        var a = At(run, index - 1);
        var b = At(run, index);
        var x = X(minute);
        return new Point(x, a.Y + (b.Y - a.Y) * (x - a.X) / (b.X - a.X));
    }

    public TrainRun? Closest(IReadOnlyList<TrainRun> runs, Point point, double tolerance)
    {
        TrainRun? result = null;
        var best = tolerance * tolerance;
        for (var index = 0; index < runs.Count; index++)
        {
            var distance = DistanceSquared(runs[index], point, tolerance);
            if (distance < best)
            {
                result = runs[index];
                best = distance;
            }
        }

        return result;
    }

    public bool Hits(TrainRun run, Point point, double tolerance) =>
        DistanceSquared(run, point, tolerance) <= tolerance * tolerance;

    private double DistanceSquared(TrainRun run, Point point, double tolerance)
    {
        if (point.X < Left - tolerance || point.X > Right + tolerance || point.Y < Top - tolerance ||
            point.Y > Bottom + tolerance)
        {
            return double.PositiveInfinity;
        }

        var nearest = double.PositiveInfinity;
        for (var index = 1; index < run.Stops.Count; index++)
        {
            var a = At(run, index - 1);
            var b = At(run, index);
            var dx = b.X - a.X;
            var dy = b.Y - a.Y;
            var t = Math.Clamp(((point.X - a.X) * dx + (point.Y - a.Y) * dy) / (dx * dx + dy * dy), 0, 1);
            var x = point.X - (a.X + dx * t);
            var y = point.Y - (a.Y + dy * t);
            nearest = Math.Min(nearest, x * x + y * y);
        }

        return nearest;
    }
}

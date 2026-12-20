namespace AppShell.Avalonia.Inventory.Controls;

using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Input;
using global::Avalonia.Media;
using ViewModels.Reports;

public sealed partial class SalesChart : UserControl
{
    private const string Thousands = "{0:0.#} тыс.";
    private Point[] _points = [];

    public SalesChart()
    {
        InitializeComponent();
        Plot.SizeChanged += (_, _) => Draw();
        DataContextChanged += (_, _) => Draw();
    }

    private void Draw()
    {
        if (DataContext is not SalesReport report || Plot.Bounds.Width < 1 || Plot.Bounds.Height < 1)
        {
            return;
        }

        var days = report.Days;
        var width = Plot.Bounds.Width;
        var height = Plot.Bounds.Height;
        var ceiling = Math.Max(10000m,
            decimal.Ceiling(days.Max(d => Math.Max(d.Amount, d.Previous)) / 10000m) * 10000m);
        High.Text = string.Format(ViewModels.Words.Culture, Thousands, ceiling / 1000);
        Middle.Text = string.Format(ViewModels.Words.Culture, Thousands, ceiling / 2000);
        FirstDay.Text = days[0].Label;
        LastDay.Text = days[^1].Label;
        DayTwo.Text = days[days.Length / 4].Label;
        DayThree.Text = days[days.Length / 2].Label;
        DayFour.Text = days[days.Length * 3 / 4].Label;

        Point Position(decimal value, int i) =>
            new(width * i / (days.Length - 1), height * (1 - (double)(value / ceiling)));

        _points = days.Select((d, i) => Position(d.Amount, i)).ToArray();
        Current.Data = Curve(_points);
        Area.Data = Curve(_points, height);
        Prior.Data = Curve(days.Select((d, i) => Position(d.Previous, i)).ToArray());
        Leave(null, null);
    }

    private static StreamGeometry Curve(Point[] points, double? baseline = null)
    {
        var path = new StreamGeometry();
        using var context = path.Open();
        context.BeginFigure(points[0], baseline.HasValue);
        for (var i = 1; i < points.Length; i++)
        {
            var a = points[i - 1];
            var b = points[i];
            var offset = (b.X - a.X) * 0.37;
            context.CubicBezierTo(new Point(a.X + offset, a.Y), new Point(b.X - offset, b.Y), b);
        }

        if (baseline is { } y)
        {
            context.LineTo(new Point(points[^1].X, y));
            context.LineTo(new Point(0, y));
        }

        context.EndFigure(baseline.HasValue);
        return path;
    }

    private void Press(object? sender, PointerPressedEventArgs args) => Inspect(sender, args);

    private void Inspect(object? sender, PointerEventArgs args)
    {
        if (_points.Length == 0 || DataContext is not SalesReport report)
        {
            return;
        }

        var x = Math.Clamp(args.GetPosition(Plot).X / Math.Max(1, Plot.Bounds.Width), 0, 1);
        var i = (int)Math.Round(x * (_points.Length - 1));
        var point = _points[i];
        Guide.Height = Plot.Bounds.Height;
        Canvas.SetLeft(Guide, point.X);
        Readout.Text = report.Days[i].Caption;
        Tip.IsVisible = Guide.IsVisible = true;
        Tip.Measure(Size.Infinity);
        Canvas.SetLeft(Tip, Math.Clamp(point.X - Tip.DesiredSize.Width / 2, 0,
            Math.Max(0, Plot.Bounds.Width - Tip.DesiredSize.Width)));
        Canvas.SetTop(Tip, point.Y < 36 ? point.Y + 10 : point.Y - 36);
        Mark(point);
    }

    private void Leave(object? sender, PointerEventArgs? args)
    {
        Tip.IsVisible = Guide.IsVisible = false;
        if (_points.Length > 0)
        {
            Mark(_points[^1]);
        }
    }

    private void Mark(Point point)
    {
        Canvas.SetLeft(Dot, point.X - 5);
        Canvas.SetTop(Dot, point.Y - 5);
    }
}

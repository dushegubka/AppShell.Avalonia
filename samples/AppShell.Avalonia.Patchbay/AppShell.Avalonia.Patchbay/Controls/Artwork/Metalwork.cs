namespace AppShell.Avalonia.Patchbay.Controls.Artwork;

using System.Globalization;
using global::Avalonia;
using global::Avalonia.Media;

/// <summary>Static mechanical artwork for the rack face and the transceiver in the inspector.</summary>
internal sealed class Metalwork
{
    private readonly DrawingContext _drawing;
    private readonly Dictionary<string, IBrush> _brushes = [];

    public Metalwork(DrawingContext drawing)
    {
        _drawing = drawing;
    }

    public static LinearGradientBrush Satin(string light, string middle, string dark, bool vertical = true) => new()
    {
        StartPoint = RelativePoint.TopLeft,
        EndPoint = new RelativePoint(vertical ? 0 : 1, vertical ? 1 : 0, RelativeUnit.Relative),
        GradientStops =
        [
            new GradientStop(Color.Parse(light), 0),
            new GradientStop(Color.Parse(middle), 0.28),
            new GradientStop(Color.Parse(dark), 1)
        ]
    };

    private IBrush Paint(string hex)
    {
        if (!_brushes.TryGetValue(hex, out var brush))
        {
            brush = Brush.Parse(hex);
            _brushes.Add(hex, brush);
        }

        return brush;
    }

    public void Box(double x, double y, double w, double h, string fill, double radius = 0) =>
        Box(x, y, w, h, Paint(fill), radius);

    public void Box(double x, double y, double w, double h, IBrush fill, double radius = 0) =>
        _drawing.DrawRectangle(fill, null, new Rect(x, y, w, h), radius, radius);

    public void Dot(double x, double y, double radius, string color) =>
        _drawing.DrawEllipse(Paint(color), null, new Point(x, y), radius, radius);

    public void Line(double x, double y, double x2, double y2, string color, double width = 1) =>
        _drawing.DrawLine(new Pen(Paint(color), width), new Point(x, y), new Point(x2, y2));

    public void Text(double x, double y, string text, double size, string color)
    {
        var label = new FormattedText(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
            new Typeface(FontFamily.Default, FontStyle.Normal, FontWeight.SemiBold), size, Paint(color));
        _drawing.DrawText(label, new Point(x, y));
    }

    public void Screw(int x, int y)
    {
        Dot(x, y, 4.7, "#090D11");
        Dot(x, y - 0.4, 3.8, "#717A83");
        Dot(x, y, 3.2, "#404853");
        Line(x - 1.7, y - 1.7, x + 1.7, y + 1.7, "#12171D", 1.2);
        Line(x + 1.7, y - 1.7, x - 1.7, y + 1.7, "#12171D", 1.2);
    }

    public void Vent(int x, int y, int count, int rows)
    {
        var mesh = new StreamGeometry();
        using (var ctx = mesh.Open())
        {
            for (var row = 0; row < rows; row++)
            {
                for (var col = 0; col < count; col++)
                {
                    var left = x + col * 5 + row % 2 * 2.5;
                    var top = y + row * 4;
                    ctx.BeginFigure(new Point(left, top), true);
                    ctx.LineTo(new Point(left + 3.5, top));
                    ctx.LineTo(new Point(left + 3.5, top + 2.6));
                    ctx.LineTo(new Point(left, top + 2.6));
                    ctx.EndFigure(true);
                }
            }
        }

        _drawing.DrawGeometry(Paint("#090D12"), null, mesh);
    }
}

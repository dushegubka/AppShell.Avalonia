namespace AppShell.Avalonia.Orbita.Controls;

using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Media;
using global::AppShell.Avalonia.Orbita.Telemetry;

public sealed partial class PowerChart : UserControl
{
    public static readonly StyledProperty<Spacecraft?> ReadingProperty =
        AvaloniaProperty.Register<PowerChart, Spacecraft?>(nameof(Reading));

    public static readonly StyledProperty<bool> DarkProperty =
        AvaloniaProperty.Register<PowerChart, bool>(nameof(Dark));

    public static readonly StyledProperty<bool> CompactProperty =
        AvaloniaProperty.Register<PowerChart, bool>(nameof(Compact));

    public static readonly StyledProperty<bool> CompareProperty =
        AvaloniaProperty.Register<PowerChart, bool>(nameof(Compare), true);

    public static readonly StyledProperty<bool> ShortIntervalProperty =
        AvaloniaProperty.Register<PowerChart, bool>(nameof(ShortInterval));

    public Spacecraft? Reading
    {
        get => GetValue(ReadingProperty);
        set => SetValue(ReadingProperty, value);
    }

    public bool Dark
    {
        get => GetValue(DarkProperty);
        set => SetValue(DarkProperty, value);
    }

    public bool Compact
    {
        get => GetValue(CompactProperty);
        set => SetValue(CompactProperty, value);
    }

    public bool Compare
    {
        get => GetValue(CompareProperty);
        set => SetValue(CompareProperty, value);
    }

    public bool ShortInterval
    {
        get => GetValue(ShortIntervalProperty);
        set => SetValue(ShortIntervalProperty, value);
    }

    public PowerChart()
    {
        InitializeComponent();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == ReadingProperty || change.Property == DarkProperty ||
            change.Property == CompactProperty || change.Property == ShortIntervalProperty ||
            change.Property == CompareProperty)
        {
            Redraw();
        }
    }

    private void OnPlotResized(object? sender, SizeChangedEventArgs args) => Redraw();

    private void Redraw()
    {
        if (Plot is null || Reading is not { } reading ||
            Plot.Bounds.Width <= 0 || Plot.Bounds.Height <= 0)
        {
            return;
        }

        var width = Plot.Bounds.Width;
        var height = Plot.Bounds.Height;
        var text = Dark ? Brushes.WhiteSmoke : Brushes.DimGray;
        Surface.Background = Dark ? Brush.Parse("#242526") : Brushes.Transparent;
        Frame.Margin = Dark ? new Thickness(16, 10, 23, 12) : new Thickness(0, 0, 15, 2);
        foreach (var label in new[] { Unit, Tick1, Tick2, Tick3, Tick4, Tick5, Time1, Time2, Time3, Time4, Time5 })
        {
            label.Foreground = text;
        }

        Time1.Text = ShortInterval ? "14:26" : "14:12";
        Time2.IsVisible = Time4.IsVisible = !ShortInterval && width >= 480;
        Time3.IsVisible = !ShortInterval && width >= 215;
        Time2.Margin = new Thickness(width * 0.25 - 6, 0, 0, 0);
        Time4.Margin = new Thickness(0, 0, width * 0.25 - 6, 0);
        var mesh = new StreamGeometry();
        using (var context = mesh.Open())
        {
            for (var index = 0; index <= 4; index++)
            {
                var x = width * index / 4;
                var y = height * index / 4;
                context.BeginFigure(new Point(0, y), false);
                context.LineTo(new Point(width, y));
                context.EndFigure(false);
                context.BeginFigure(new Point(x, 0), false);
                context.LineTo(new Point(x, height));
                context.EndFigure(false);
            }
        }

        Mesh.Data = mesh;
        Mesh.Stroke = Dark ? Brushes.DimGray : Brushes.Silver;
        Reference.IsVisible = Compare;
        Reference.Stroke = text;
        var ticks = new[] { Tick1, Tick2, Tick3, Tick4, Tick5 };
        for (var index = 0; index < ticks.Length; index++)
        {
            Canvas.SetTop(ticks[index], height * index / 4 - 8);
            ticks[index].IsVisible = height >= 87 || index % 2 == 0;
        }

        Selection.IsVisible = Boundary.IsVisible = Dark && !Compact && !ShortInterval;
        Selection.Width = width * 0.30;
        Selection.Height = height;
        Canvas.SetLeft(Selection, width * 0.70);
        Boundary.StartPoint = new Point(width * 0.70, 0);
        Boundary.EndPoint = new Point(width * 0.70, height);
        Interval.IsVisible = Selection.IsVisible && width > 380;
        Canvas.SetLeft(Interval, width * 0.70 + 12);
        Canvas.SetTop(Interval, 10);

        var first = ShortInterval ? 42 : 0;
        var points = new Point[reading.Trace.Count - first];
        for (var i = 0; i < points.Length; i++)
        {
            points[i] = new Point(i * width / (points.Length - 1),
                (double)((reading.Expected - reading.Trace[first + i]) / 0.40m) * height);
        }

        Curve.Points = points;
        Reference.Points = Dark
            ? Enumerable.Range(0, points.Length).Select(i => new Point(points[i].X,
                (double)((reading.Expected - reading.PreviousTrace[first + i]) / 0.40m) * height)).ToArray()
            : [new Point(0, 1), new Point(width, 1)];
        Curve.Stroke = Last.Fill = Brush.Parse(Dark ? "#FF642C" : "#E74915");
        Canvas.SetLeft(Last, width - 5.5);
        Canvas.SetTop(Last, points[^1].Y - 5.5);
        EndLabel.IsVisible = Dark;
        ValueLabel.Text = reading.TotalLabel;
        Canvas.SetLeft(EndLabel, width - 60);
        Canvas.SetTop(EndLabel, Math.Max(0, points[^1].Y - 35));
    }
}

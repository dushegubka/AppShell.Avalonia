namespace AppShell.Avalonia.Orbita.Telemetry;

using System.Globalization;

public sealed class Spacecraft
{
    private const decimal ExpectedPanelPower = 1.05m;
    private static readonly CultureInfo _culture = CultureInfo.GetCultureInfo("ru-RU");

    public Spacecraft(string name, int orbit, int altitude, int charge, string station, decimal panelA, decimal panelB)
    {
        Name = name;
        Orbit = orbit;
        Altitude = altitude;
        Charge = charge;
        Station = station;
        PanelA = panelA;
        PanelB = panelB;
        Trace = Readings();
        PreviousTrace = Enumerable.Range(0, Trace.Count)
            .Select(i => Expected - (decimal)(0.003 + Math.Cos(i * 0.3) * 0.002)).ToArray();
    }

    public string Name { get; }
    public int Orbit { get; }
    public int Altitude { get; }
    public int Charge { get; }
    public string Station { get; }
    public decimal PanelA { get; }
    public decimal PanelB { get; }
    public decimal Total => PanelA + PanelB;
    public decimal Expected => ExpectedPanelPower * 2;
    public decimal DeviationPercent => Math.Round((Total / Expected - 1) * 100, 1);
    public IReadOnlyList<decimal> Trace { get; }
    public IReadOnlyList<decimal> PreviousTrace { get; }

    public string TotalLabel => Total.ToString("F2", _culture);
    public string Deviation => DeviationPercent.ToString("+0.0;−0.0;0.0", _culture) + " %";
    public string PowerA => Kilowatts(PanelA);
    public string PowerB => Kilowatts(PanelB);
    public string Power => Kilowatts(Total);
    public string ExpectedPower => Kilowatts(Expected);
    public bool HasWarning => DeviationPercent < -10;
    public string Pass => Orbit.ToString(CultureInfo.InvariantCulture);
    public string PreviousPass => (Orbit - 1).ToString(CultureInfo.InvariantCulture);

    private static string Kilowatts(decimal value) => value.ToString("F2", _culture) + " кВт";

    private decimal[] Readings()
    {
        // The demo traces represent one sample every twenty seconds, ending at the reported reading.
        var points = new decimal[61];
        for (var index = 0; index < points.Length; index++)
        {
            var t = (double)index / (points.Length - 1);
            var noise = Math.Sin(index * 0.69) * 0.007 + Math.Sin(index * 1.83) * 0.004;
            var fraction = (decimal)(0.65 * t + 0.35 * t * t * t);
            points[index] = 2.06m + (Total - 2.06m) * fraction + (decimal)noise;
        }

        points[^1] = Total;
        return points;
    }
}

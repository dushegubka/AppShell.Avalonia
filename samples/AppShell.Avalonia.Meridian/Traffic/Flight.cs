namespace AppShell.Avalonia.Meridian.Traffic;

public sealed record Flight(
    int Id,
    string Code,
    string City,
    string Airport,
    string Aircraft,
    int Passengers,
    Gate Gate,
    int Start,
    int Duration,
    Handling Service)
{
    private const string TimeFormat = "HH:mm";
    private const string DayFormat = "dd.MM";
    private const string PeriodFormat = "{0} – {1}";
    private static readonly DateTime _epoch = new(2026, 6, 12);

    public int End => Start + Duration + Service.ExtraMinutes;
    public string Day => FormatDay(Start);
    public string Begins => FormatTime(Start);
    public string Departs => FormatTime(End);
    public string Period => string.Format(PeriodFormat, Begins, Departs);

    public static string FormatDay(int minute) => _epoch.AddMinutes(minute)
        .ToString(DayFormat, System.Globalization.CultureInfo.InvariantCulture);

    public static string FormatTime(int minute) => _epoch.AddMinutes(minute)
        .ToString(TimeFormat, System.Globalization.CultureInfo.InvariantCulture);
}

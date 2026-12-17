namespace AppShell.Avalonia.Clinic.Operations;

using global::AppShell.Avalonia.Clinic.Simulation;

public sealed class StockMovement
{
    private const string LotExpiry = "Годен до {0:dd.MM.yyyy}";
    private const string Issue = "Исполнение по карте МК-{0:000000}";
    public required int Units { get; init; }
    public required string Lot { get; init; }
    public required DateOnly Expires { get; init; }
    public int Patient { get; init; }

    public string Details => Patient == 0
        ? string.Format(DemoCalendar.Culture, LotExpiry, Expires)
        : string.Format(Issue, Patient);
}

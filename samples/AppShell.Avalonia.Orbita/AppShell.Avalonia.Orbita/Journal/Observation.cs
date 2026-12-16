namespace AppShell.Avalonia.Orbita.Journal;

using global::AppShell.Avalonia.Orbita.Telemetry;

public sealed record Observation(
    Spacecraft Vehicle,
    SolarPanel Panel,
    EventKind Kind,
    Shift Recipient,
    string Comment,
    bool IncludeChart)
{
    public string Subject => $"{Vehicle.Name}  ·  Панель {Panel}";
    public string Title => JournalLabels.Name(Kind);
}

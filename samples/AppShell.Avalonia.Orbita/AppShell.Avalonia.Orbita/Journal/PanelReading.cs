namespace AppShell.Avalonia.Orbita.Journal;

using global::AppShell.Avalonia.Orbita.Telemetry;

public sealed record PanelReading(Spacecraft Vehicle, SolarPanel Panel)
{
    public string Name => $"Панель {Panel}";
    public string Subject => $"{Vehicle.Name} · {Name}";
    public string Power => Panel == SolarPanel.A ? Vehicle.PowerA : Vehicle.PowerB;
}

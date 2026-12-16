namespace AppShell.Avalonia.Orbita.Telemetry;

public static class Fleet
{
    public static Spacecraft Vector12 { get; } = new("Вектор-12", 4817, 548, 86, "Кируна", 1.05m, 0.79m);

    public static IReadOnlyList<Spacecraft> All { get; } =
    [
        Vector12,
        new("Вектор-07", 5280, 563, 91, "Рейкьявик", 1.04m, 1.02m),
        new("Вектор-03", 6421, 531, 72, "Тромсё", 0.98m, 0.94m)
    ];
}

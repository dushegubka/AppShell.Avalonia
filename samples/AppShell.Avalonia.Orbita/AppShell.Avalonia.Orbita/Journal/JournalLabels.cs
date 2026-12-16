namespace AppShell.Avalonia.Orbita.Journal;

public static class JournalLabels
{
    public const string PowerDrop = "Снижение мощности";
    public const string TelemetryCheck = "Проверка телеметрии";
    public const string Observation = "Наблюдение";
    public const string FirstShift = "Смена А";
    public const string SecondShift = "Смена Б";
    public const string ThirdShift = "Смена В";
    public const string Interval = "14:26–14:32 UTC";
    public const string Suggestion = "Проверить на следующем витке.";

    public static string Name(EventKind value) => value switch
    {
        EventKind.PowerDrop => PowerDrop,
        EventKind.TelemetryCheck => TelemetryCheck,
        EventKind.Observation => Observation,
        _ => throw new ArgumentOutOfRangeException(nameof(value))
    };

    public static string Name(Shift value) => value switch
    {
        Shift.A => FirstShift,
        Shift.B => SecondShift,
        Shift.C => ThirdShift,
        _ => throw new ArgumentOutOfRangeException(nameof(value))
    };
}

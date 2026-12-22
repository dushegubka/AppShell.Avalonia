namespace AppShell.Avalonia.Dispatch.Operations;

public static class Timetable
{
    public const int Distance = 156;
    public const int Start = 14 * 60 + 32;
    public const string RunFormat = "№ {0}";
    public const string DistanceFormat = "{0} км";
    public const string CrewFormat = "Бригада {0:D2}";
    public const string TicketFormat = "ДС-{0}";
    public const string ChangeFormat = "{0} → {1}  ·  путь {2}";

    public static IReadOnlyList<string> Stations { get; } =
        Array.AsReadOnly<string>(["Северная", "Речной порт", "Дубровка", "Сосново", "Лесная", "Озёрная", "Приозёрск"]);

    internal static IReadOnlyList<int> Distances { get; } = [0, 23, 54, 80, 105, 131, Distance];
    internal static IReadOnlyList<string> Series { get; } = ["ЭС2Г", "ЭП2Д", "2ЭС6"];

    public static string Clock(int minutes) => TimeOnly.MinValue.AddMinutes(minutes).ToString("HH:mm",
        System.Globalization.CultureInfo.InvariantCulture);

    internal static IReadOnlyList<Crew> CreateCrews() => Array.AsReadOnly<Crew>(
    [
        new() { Id = 14, Name = "Иван Морозов", Initials = "ИМ", Depot = "ТЧ-1 · Северная" },
        new() { Id = 8, Name = "Анна Белова", Initials = "АБ", Depot = "ТЧ-2 · Сосново" },
        new() { Id = 21, Name = "Павел Орлов", Initials = "ПО", Depot = "ТЧ-4 · Приозёрск" },
        new() { Id = 7, Name = "Егор Левин", Initials = "ЕЛ", Depot = "ТЧ-1 · Северная" },
        new() { Id = 18, Name = "София Маркова", Initials = "СМ", Depot = "ТЧ-4 · Приозёрск" },
        new() { Id = 5, Name = "Виктор Серов", Initials = "ВС", Depot = "ТЧ-2 · Сосново" }
    ]);

    internal static TrainRun[] CreateRuns(IReadOnlyList<Crew> crews) =>
    [
        new(742, ServiceKind.Express, false, 829, 76, 12, 3, crews[0]),
        new(6215, ServiceKind.Regional, true, 818, 100, 0, 1, crews[1]),
        new(3028, ServiceKind.Freight, false, 782, 140, 6, 4, crews[2]),
        new(751, ServiceKind.Express, true, 853, 74, 0, 2, crews[3]),
        new(6302, ServiceKind.Regional, false, 866, 108, 0, 1, crews[4]),
        new(2107, ServiceKind.Freight, true, 770, 145, 0, 4, crews[5]),
        new(721, ServiceKind.Express, true, 790, 78, 0, 1, crews[1]),
        new(6128, ServiceKind.Regional, false, 806, 96, 0, 2, crews[2]),
        new(762, ServiceKind.Express, false, 886, 80, 0, 3, crews[0]),
        new(6307, ServiceKind.Regional, true, 887, 108, 8, 1, crews[5]),
        new(3130, ServiceKind.Freight, false, 902, 148, 0, 4, crews[1]),
        new(745, ServiceKind.Express, true, 923, 76, 0, 2, crews[4])
    ];
}

namespace AppShell.Avalonia.Clinic.Simulation;

using global::AppShell.Avalonia.Clinic.Records;

public static class Patients
{
    public const int Count = 100_000;

    private static readonly string[] _women =
        ["Анна", "Вера", "Елена", "Мария", "Софья", "Ольга", "Надежда", "Наталья", "Евгения", "Инна", "Арина", "Лидия"];

    private static readonly string[] _men =
    [
        "Павел", "Лев", "Михаил", "Игорь", "Егор", "Дмитрий", "Владимир", "Сергей", "Степан", "Кирилл", "Антон",
        "Алексей"
    ];

    private static readonly string[] _families =
    [
        "Соловьёв", "Рябов", "Некрасов", "Смирнов", "Белов", "Морозов", "Мельников", "Воронцов", "Савельев", "Андреев",
        "Богданов", "Орехов", "Орлов", "Соколов", "Никитин", "Степанов", "Иванов", "Фёдоров", "Лебедев", "Минин",
        "Назаров", "Зимин", "Громов", "Попов", "Козлов", "Кузнецов"
    ];

    private static readonly Patient[] _today =
    [
        new(1, "Лебедев Алексей Юрьевич", new(1977, 7, 21), 4),
        new(2, "Васильева Анна Игоревна", new(1993, 5, 1), 4),
        new(3, "Соколова Мария Андреевна", new(1992, 4, 12), 4),
        new(4, "Миронов Павел Олегович", new(1984, 11, 23), 4),
        new(5, "Романова Вера Сергеевна", new(1987, 9, 14), 4),
        new(6, "Фёдоров Иван Денисович", new(2004, 6, 16), 4),
        new(7, "Котова Алёна Ильинична", new(1994, 10, 25), 4),
        new(8, "Белов Семён Никитич", new(1966, 2, 6), 4),
        new(9, "Тихонова Ольга Олеговна", new(1990, 8, 24), 4),
        new(10, "Данилов Егор Борисович", new(2013, 4, 12), 4),
        new(11, "Медведева Дарья Антоновна", new(2010, 5, 22), 4),
        new(12, "Рогова Соня Глебовна", new(2016, 2, 3), 4)
    ];

    private static readonly string[] _father =
    [
        "Павлов", "Львов", "Михайлов", "Игорев", "Егоров", "Дмитриев", "Владимиров", "Сергеев", "Степанов", "Кириллов",
        "Антонов", "Алексеев"
    ];

    internal static int? Match(string name, DateOnly birth)
    {
        // Generated cards repeat their birth month every 12 IDs. Compare names only for matching dates.
        for (var id = 12 + birth.Month - 1; id <= Count; id += 12)
        {
            if (id > _today.Length && Birthday(id) == birth &&
                string.Equals(Get(id).Name, name, StringComparison.OrdinalIgnoreCase))
            {
                return id;
            }
        }

        return null;
    }

    private static DateOnly Birthday(int id) => new(1951 + id * 7 % 58, 1 + id % 12, 1 + id * 11 % 28);

    public static Patient Get(int id)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(id, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(id, Count);
        if (id <= _today.Length)
        {
            return _today[id - 1];
        }

        var female = id % 2 == 0;
        var last = _families[id / 2 % _families.Length] + (female ? "а" : "");
        var first = (female ? _women : _men)[id / 52 % _men.Length];
        var middle = _father[id / 624 % _father.Length] + (female ? "на" : "ич");
        var birth = Birthday(id);
        return new Patient(id, string.Join(' ', last, first, middle), birth,
            id is 401 or Count ? 4 : id % 40 + 1);
    }
}

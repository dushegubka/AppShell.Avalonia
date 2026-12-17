namespace AppShell.Avalonia.Clinic.Records;

using global::AppShell.Avalonia.Clinic.Simulation;

public sealed record Patient
{
    private const string CodeFormat = "МК-{0:000000}";
    private const string AreaFormat = "Участок {0:00}";
    private const string BornFormat = "{0:dd.MM.yyyy}  ·  {1} {2}";
    private const string One = "год";
    private const string Few = "года";
    private const string Many = "лет";

    public Patient(int id, string name, DateOnly birth, int area)
    {
        Id = id;
        Name = name;
        Birth = birth;
        Area = area;
        var parts = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        Initials = string.Concat(parts.Take(2).Select(part => part[0]));
        ShortName = string.Join(' ', parts.Take(2));
    }

    public int Id { get; }
    public int Area { get; init; }
    public string Name { get; }
    public string ShortName { get; }
    public string Initials { get; }
    public DateOnly Birth { get; }

    public int Age => DemoCalendar.Today.Year - Birth.Year -
                      (Birth.AddYears(DemoCalendar.Today.Year - Birth.Year) > DemoCalendar.Today ? 1 : 0);

    public bool Child => Age < 18;
    public string Policy => $"OMS-DEMO-{Id:000000}";
    public string Insurance => $"SN-DEMO-{Id:000000}";
    public string Card => string.Format(CodeFormat, Id);
    public string AreaLabel => string.Format(AreaFormat, Area);

    public string BirthLabel => string.Format(BornFormat, Birth, Age,
        Age % 100 is >= 11 and <= 14 ? Many : (Age % 10) switch { 1 => One, 2 or 3 or 4 => Few, _ => Many });
}

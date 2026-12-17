namespace AppShell.Avalonia.Clinic.Simulation;

using System.Globalization;
using global::AppShell.Avalonia.Clinic.Records;

public static class DemoCalendar
{
    public static DateOnly Today { get; } = new(2026, 12, 17);
    public static CultureInfo Culture { get; } = CultureInfo.GetCultureInfo("ru-RU");

    // Five-day demonstration calendar. Federal transfers for 2026 and 2027, without regional holidays.
    public static bool IsWorking(DateOnly date)
    {
        if (date == new DateOnly(2027, 2, 20))
        {
            return true;
        }

        if (date.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
        {
            return false;
        }

        return (date.Month, date.Day) switch
        {
            (1, <= 8) or (2, 23) or (3, 8) or (5, 1 or 9) or (6, 12) or (11, 4) => false,
            (1, 9) or (3, 9) when date.Year == 2026 => false,
            (2, 22) or (5, 3) or (11, 5) when date.Year == 2027 => false,
            (5, 10) when date.Year == 2027 => false,
            (5, 11) when date.Year == 2026 => false,
            (6, 14) when date.Year == 2027 => false,
            (12, 31) when date.Year is 2026 or 2027 => false,
            _ => true
        };
    }

    public static DateOnly AddWorkdays(DateOnly date, int count)
    {
        while (count > 0)
        {
            date = date.AddDays(1);
            if (IsWorking(date))
            {
                count--;
            }
        }

        return date;
    }

    public static DateOnly? Next(Group group, DateOnly start, DateOnly lastVisit, bool first = false) => group switch
    {
        Group.D1 => lastVisit.AddMonths(1),
        Group.D2 => lastVisit.AddMonths(lastVisit < start.AddYears(1) ? 1 : 2),
        Group.D3 => lastVisit.AddMonths(3),
        Group.D4 => lastVisit.AddYears(1),
        Group.D5 when first => AddWorkdays(start, 10),
        Group.D5 => lastVisit.AddMonths(1),
        _ => null
    };
}

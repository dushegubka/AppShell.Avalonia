namespace AppShell.Avalonia.Clinic.ViewModels.Visit;

using global::AppShell.Avalonia.Clinic.Simulation;

public sealed class DayItem
{
    public DayItem(DateOnly date, DateOnly current)
    {
        Date = date;
        Selected = date == current;
    }

    public DateOnly Date { get; }
    public bool Selected { get; }
    public string Weekday => Date.ToString("ddd", DemoCalendar.Culture).ToUpperInvariant();
    public string Number => Date.Day.ToString();
    public bool IsToday => Date == DemoCalendar.Today;
}

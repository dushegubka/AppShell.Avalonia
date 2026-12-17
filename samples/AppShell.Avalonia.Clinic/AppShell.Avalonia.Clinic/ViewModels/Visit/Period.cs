namespace AppShell.Avalonia.Clinic.ViewModels.Visit;

using global::AppShell.Avalonia.Clinic.Simulation;

public sealed class Period
{
    private const string Tip = "{0} г. · документов за год — {1}";

    public Period(int value, int count, int maximum, int active)
    {
        Value = value;
        Height = 4 + 22d * count / maximum;
        Label = value.ToString();
        Active = value == active;
        Highlight = Active || active == 0 && value == DemoCalendar.Today.Year;
        Hint = string.Format(Tip, value, count);
    }

    public string Label { get; }
    public int Value { get; }
    public double Height { get; }
    public bool Active { get; }
    public bool Highlight { get; }
    public string Hint { get; }
}

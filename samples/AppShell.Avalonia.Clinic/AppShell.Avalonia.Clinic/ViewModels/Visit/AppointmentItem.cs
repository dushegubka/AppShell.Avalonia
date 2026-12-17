namespace AppShell.Avalonia.Clinic.ViewModels.Visit;

using global::AppShell.Avalonia.Clinic.Records;
using global::AppShell.Avalonia.Clinic.ViewModels.Work;

public sealed class AppointmentItem
{
    private const string LabelFormat = "{0}  ·  {1}";
    private const string Primary = "Первичный";
    private const string Repeat = "Повторный";

    public AppointmentItem(Booking booking, int selected)
    {
        Person = booking.Person;
        Time = booking.Time.ToString("HH:mm");
        Selected = Person.Id == selected;
        State = booking.State;
        Label = string.Format(LabelFormat, Person.Id % 3 == 1 ? Primary : Repeat, State.Badge());
    }

    public Patient Person { get; }
    public string Time { get; }
    public string Label { get; }
    public Attendance State { get; }
    public bool Selected { get; }
    public bool Done => State == Attendance.Complete;
    public bool Waiting => State == Attendance.Waiting;
    public bool Active => State == Attendance.InProgress;
    public bool Blue => Person.Id % 4 == 1;
    public bool Pink => Person.Id % 4 == 2;
    public bool Green => Person.Id % 4 == 0;
}

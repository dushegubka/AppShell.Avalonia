namespace AppShell.Avalonia.Clinic.Records;

public sealed class Booking
{
    public Booking(Patient person, DateOnly date, TimeOnly time, Attendance state)
    {
        Person = person;
        Date = date;
        Time = time;
        State = state;
    }

    public Patient Person { get; }
    public DateOnly Date { get; }
    public TimeOnly Time { get; }
    public Attendance State { get; }
}

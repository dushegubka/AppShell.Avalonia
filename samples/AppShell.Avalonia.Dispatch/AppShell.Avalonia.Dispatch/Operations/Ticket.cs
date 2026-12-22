namespace AppShell.Avalonia.Dispatch.Operations;

public sealed record Ticket
{
    public required int Number { get; init; }
    public required int SubmittedAt { get; init; }
    public required Revision Draft { get; init; }
    public string Code => string.Format(Timetable.TicketFormat, Number);
    public string Time => Timetable.Clock(SubmittedAt);
}

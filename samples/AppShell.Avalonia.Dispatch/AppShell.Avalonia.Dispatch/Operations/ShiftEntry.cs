namespace AppShell.Avalonia.Dispatch.Operations;

public sealed record ShiftEntry
{
    public required int Train { get; init; }
    public required string Time { get; init; }
    public required string Text { get; init; }
    public required string Detail { get; init; }
    public string Code => string.Format(Timetable.RunFormat, Train);
}

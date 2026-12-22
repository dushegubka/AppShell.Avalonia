namespace AppShell.Avalonia.Dispatch.Operations;

public sealed record Crew
{
    public required int Id { get; init; }
    public required string Name { get; init; }
    public required string Initials { get; init; }
    public required string Depot { get; init; }
    public string Code => string.Format(Timetable.CrewFormat, Id);
}

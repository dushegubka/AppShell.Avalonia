namespace AppShell.Avalonia.Dispatch.Operations;

public sealed record Revision
{
    public Revision(TrainRun run, int delay, int track, Crew crew, string reason)
    {
        Run = run;
        Delay = delay;
        Track = track;
        Crew = crew;
        Reason = reason;
    }

    public TrainRun Run { get; }
    public int Delay { get; }
    public int Track { get; }
    public Crew Crew { get; }
    public string Reason { get; }

    public string Change => string.Format(Timetable.ChangeFormat, Timetable.Clock(Run.Arrival),
        Timetable.Clock(Run.Departure + Run.Duration + Delay), Track);
}

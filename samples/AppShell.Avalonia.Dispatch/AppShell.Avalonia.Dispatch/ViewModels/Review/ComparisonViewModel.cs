namespace AppShell.Avalonia.Dispatch.ViewModels.Review;

using global::AppShell.Avalonia.Dispatch.Operations;

public sealed class ComparisonViewModel
{
    private const string DeltaFormat = "{0:+#;−#;0} мин";
    private const string TrackLabel = "Путь {0}";

    public ComparisonViewModel(Ticket ticket)
    {
        Ticket = ticket;
        var draft = ticket.Draft;
        var proposed = draft.Run.Apply(draft);
        var delta = string.Format(DeltaFormat, proposed.Arrival - draft.Run.Arrival);
        Arrival = proposed.ArrivalText;
        Track = string.Format(TrackLabel, proposed.Track);
        Stops = draft.Run.Stops.Zip(proposed.Stops, (old, next) => new StopChange
        {
            Station = old.Station,
            Before = old.Time,
            After = next.Time,
            Difference = delta
        }).ToArray();
    }

    public Ticket Ticket { get; }
    public string Arrival { get; }
    public string Track { get; }
    public IReadOnlyList<StopChange> Stops { get; }
}

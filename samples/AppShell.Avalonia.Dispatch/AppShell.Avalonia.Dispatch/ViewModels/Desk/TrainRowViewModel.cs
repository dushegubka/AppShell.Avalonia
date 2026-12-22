namespace AppShell.Avalonia.Dispatch.ViewModels.Desk;

using global::AppShell.Avalonia.Dispatch.Operations;

public sealed class TrainRowViewModel
{
    private const string Arrived = "Прибыл";
    private const string Scheduled = "Ожидается";
    private const string EnRoute = "В пути";

    public TrainRowViewModel(TrainRun run, int now, bool selected)
    {
        Run = run;
        Selected = selected;
        Moving = now >= run.Start && now < run.Arrival;
        State = now < run.Start ? Scheduled : Moving ? EnRoute : Arrived;
        var next = run.Stops.FirstOrDefault(stop => stop.Minute > now, run.Stops[^1]);
        Next = next.Station;
        Expected = next.Time;
    }

    public TrainRun Run { get; }
    public bool Selected { get; }
    public bool Moving { get; }
    public string State { get; }
    public string Next { get; }
    public string Expected { get; }
    public bool IsExpress => Run.Kind == ServiceKind.Express;
    public bool IsFreight => Run.Kind == ServiceKind.Freight;
    public bool IsRegional => Run.Kind == ServiceKind.Regional;
}

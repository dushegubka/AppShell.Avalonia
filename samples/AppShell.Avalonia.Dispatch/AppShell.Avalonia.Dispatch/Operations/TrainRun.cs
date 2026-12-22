namespace AppShell.Avalonia.Dispatch.Operations;

public sealed class TrainRun
{
    private const string OnTime = "По графику";
    private const string DelayFormat = "+{0} мин";
    private const string ExpressName = "Скоростной";
    private const string RegionalName = "Пригородный";
    private const string FreightName = "Грузовой";
    private const string TrackFormat = "Путь {0}";
    private const string RouteFormat = "{0}  →  {1}";
    private const string UnitsFormat = "{0} вагонов";
    private const string LengthFormat = "{0} мин";
    private const string SeriesFormat = "{0} · {1:D3}";

    internal TrainRun(int number, ServiceKind kind, bool reverse, int departure, int duration,
        int delay, int track, Crew crew)
    {
        Number = number;
        Kind = kind;
        Reverse = reverse;
        Departure = departure;
        Duration = duration;
        Delay = delay;
        Track = track;
        Crew = crew;
        var stations = Timetable.Stations;
        var stops = new Stop[stations.Count];
        for (var index = 0; index < stops.Length; index++)
        {
            var station = reverse ? stations.Count - 1 - index : index;
            var km = Timetable.Distances[station];
            var progress = reverse ? Timetable.Distance - km : km;
            stops[index] = new Stop(stations[station], departure + delay +
                                                       (int)Math.Round(progress * (double)duration /
                                                                       Timetable.Distance), progress);
        }

        Stops = Array.AsReadOnly(stops);
    }

    public int Number { get; }
    public ServiceKind Kind { get; }
    public bool Reverse { get; }
    public int Departure { get; }
    public int Duration { get; }
    public int Delay { get; }
    public int Track { get; }
    public Crew Crew { get; }
    public int Start => Departure + Delay;
    public int Arrival => Start + Duration;
    public IReadOnlyList<Stop> Stops { get; }
    public string Origin => Stops[0].Station;
    public string Destination => Stops[^1].Station;
    public string Code => string.Format(Timetable.RunFormat, Number);
    public string Route => string.Format(RouteFormat, Origin, Destination);
    public string TrackLabel => string.Format(TrackFormat, Track);
    public string ArrivalText => Timetable.Clock(Arrival);
    public string DepartureText => Timetable.Clock(Start);
    public string PlannedArrival => Timetable.Clock(Arrival - Delay);
    public string DelayText => Delay == 0 ? OnTime : string.Format(DelayFormat, Delay);
    public bool IsDelayed => Delay > 0;
    public string TravelTime => string.Format(LengthFormat, Duration);
    public string Series => string.Format(SeriesFormat, Timetable.Series[(int)Kind], Number % 100);

    public string Units =>
        string.Format(UnitsFormat, Kind == ServiceKind.Freight ? 52 : Kind == ServiceKind.Express ? 10 : 8);

    public string Category => Kind switch
    {
        ServiceKind.Express => ExpressName,
        ServiceKind.Regional => RegionalName,
        _ => FreightName
    };

    internal TrainRun Apply(Revision revision) =>
        new(Number, Kind, Reverse, Departure, Duration, revision.Delay, revision.Track, revision.Crew);

    public double Progress(int now) => Math.Clamp((now - Start) / (double)Duration, 0, 1);
}

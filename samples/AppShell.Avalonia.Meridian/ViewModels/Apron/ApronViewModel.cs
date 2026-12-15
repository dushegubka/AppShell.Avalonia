namespace AppShell.Avalonia.Meridian.ViewModels.Apron;

using global::AppShell.Avalonia.Meridian.Planning;
using global::AppShell.Avalonia.Meridian.Traffic;
using global::AppShell.Avalonia.Meridian.ViewModels.Flights;

public sealed class ApronViewModel : Bindable
{
    private readonly DispatchBoard _board;
    private readonly TrafficClock _clock;
    private readonly FocusViewModel _focus;
    private Stand[] _stands = [];
    private FlightRow[] _nearby = [];
    private double _zoom = 1;

    public ApronViewModel(DispatchBoard board, TrafficClock clock, FocusViewModel focus)
    {
        _board = board;
        _clock = clock;
        _focus = focus;
        Refresh();
    }

    public Stand[] Stands => _stands;
    public FlightRow[] Nearby => _nearby;
    public int Occupied => _stands.Count(item => item.Occupied);
    public bool Live => Minute == _clock.Minute;
    public string Time => Flight.FormatTime(Minute);
    public double Zoom => _zoom;
    public bool CanZoomIn => Zoom < 2;
    public bool CanZoomOut => Zoom > 1;

    private int Minute
    {
        get
        {
            var flight = _focus.Current;
            return _clock.Minute >= flight.Start && _clock.Minute < flight.End
                ? _clock.Minute
                : flight.Start + flight.Duration / 2;
        }
    }

    public void ZoomIn() => Scale(_zoom + 0.25);
    public void ZoomOut() => Scale(_zoom - 0.25);
    public void Reset() => Scale(1);

    private void Scale(double amount)
    {
        Set(ref _zoom, Math.Clamp(amount, 1, 2), nameof(Zoom));
        Notify(nameof(CanZoomIn));
        Notify(nameof(CanZoomOut));
    }

    public Task Inspect(Stand stand) => stand.Flight is { } flight
        ? _focus.Select(flight)
        : _focus.Move(stand.Gate);

    internal void Refresh()
    {
        var minute = Minute;
        var current = _focus.Current;
        var schedule = _board.Snapshot;
        var stands = new Stand[TrafficSeed.Gates.Count];
        var flights = new List<FlightRow>();
        foreach (var gate in TrafficSeed.Gates)
        {
            var flight = schedule.Range(gate, minute, minute + 1).FirstOrDefault();
            stands[(int)gate] = new Stand(gate, flight, current.Gate == gate);
            if (flight is not null)
            {
                flights.Add(FlightRow.Create(flight, minute, current.Id));
            }
        }

        Set(ref _stands, stands, nameof(Stands));
        Set(ref _nearby, flights.OrderByDescending(item => item.Selected).ThenBy(item => item.End).ToArray(),
            nameof(Nearby));
        Notify(nameof(Occupied));
        Notify(nameof(Live));
        Notify(nameof(Time));
    }
}

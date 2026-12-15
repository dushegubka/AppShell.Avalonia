namespace AppShell.Avalonia.Meridian.ViewModels.Flights;

using global::AppShell.Avalonia.Meridian.Planning;
using global::AppShell.Avalonia.Meridian.Traffic;

public sealed class CatalogViewModel : Bindable
{
    private readonly DispatchBoard _board;
    private readonly TrafficClock _clock;
    private readonly FocusViewModel _focus;
    private string? _query;
    private bool _active;
    private bool _reverse;
    private bool _stale = true;
    private FlightOrder _order = FlightOrder.Gate;
    private FlightRow[] _rows = [];

    public CatalogViewModel(DispatchBoard board, TrafficClock clock, FocusViewModel focus)
    {
        _board = board;
        _clock = clock;
        _focus = focus;
    }

    public FlightRow[] Rows => _rows;
    public bool Empty => _rows.Length == 0;
    public bool Active => _active;
    public bool ByGate => _order == FlightOrder.Gate;
    public bool ByTime => _order == FlightOrder.Departure;
    public bool ByCity => _order == FlightOrder.Destination;
    public bool Reverse => _reverse;

    public string? Query
    {
        get => _query;
        set
        {
            if (Set(ref _query, value))
            {
                Refresh();
            }
        }
    }

    public void ToggleActive()
    {
        Set(ref _active, !_active, nameof(Active));
        Refresh();
    }

    public void ByDeparture() => Sort(FlightOrder.Departure);
    public void GroupByGate() => Sort(FlightOrder.Gate);
    public void ByDestination() => Sort(FlightOrder.Destination);

    private void Sort(FlightOrder order)
    {
        _reverse = _order == order && !_reverse;
        _order = order;
        Notify(nameof(ByCity));
        Notify(nameof(ByGate));
        Notify(nameof(ByTime));
        Notify(nameof(Reverse));
        Refresh();
    }

    internal void Invalidate() => _stale = true;

    public Task Load(CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        if (_stale)
        {
            Refresh();
        }

        return Task.CompletedTask;
    }

    internal void Refresh()
    {
        _stale = false;
        var query = Query?.Trim();
        var minute = _clock.Minute;
        IEnumerable<Flight> results = _board.Snapshot.Flights;
        if (_active)
        {
            results = results.Where(item => item.Start <= minute && item.End > minute);
        }

        if (!string.IsNullOrEmpty(query))
        {
            results = results.Where(item => item.Code.Contains(query, StringComparison.OrdinalIgnoreCase)
                                            || item.City.Contains(query, StringComparison.OrdinalIgnoreCase)
                                            || item.Airport.Contains(query, StringComparison.OrdinalIgnoreCase)
                                            || item.Gate.ToString()
                                                .Contains(query, StringComparison.OrdinalIgnoreCase));
        }

        results = _order switch
        {
            FlightOrder.Gate => results.OrderBy(item => item.Gate).ThenBy(item => item.Start),
            FlightOrder.Destination => results.OrderBy(item => item.City, StringComparer.CurrentCultureIgnoreCase)
                .ThenBy(item => item.End),
            _ => results.OrderBy(item => item.End)
        };
        if (_reverse)
        {
            results = results.Reverse();
        }

        Gate? previous = null;
        var current = _focus.Current.Id;
        var rows = new List<FlightRow>();
        foreach (var item in results)
        {
            rows.Add(FlightRow.Create(item, minute, current, ByGate && previous != item.Gate));
            previous = item.Gate;
        }

        Set(ref _rows, rows.ToArray(), nameof(Rows));
        Notify(nameof(Empty));
    }
}

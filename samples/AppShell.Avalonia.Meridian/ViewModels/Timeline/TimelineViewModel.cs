namespace AppShell.Avalonia.Meridian.ViewModels.Timeline;

using global::AppShell.Avalonia.Meridian.Planning;
using global::AppShell.Avalonia.Meridian.Traffic;
using global::AppShell.Avalonia.Meridian.ViewModels.Flights;

public sealed class TimelineViewModel : Bindable
{
    public const int LaneHeight = 30;
    private static readonly int[] _ranges = [120, 240, 360, 480];
    private readonly DispatchBoard _board;
    private readonly TrafficClock _clock;
    private readonly FocusViewModel _focus;
    private int _zoom = 1;
    private int _origin;
    private bool _dragging;
    private bool _refreshPending;
    private double _width = 1100;
    private Block[] _blocks = [];
    private Tick[] _ticks = [];

    public TimelineViewModel(DispatchBoard board, TrafficClock clock, FocusViewModel focus)
    {
        _board = board;
        _clock = clock;
        _focus = focus;
        Now();
    }

    public IReadOnlyList<Gate> Gates => TrafficSeed.Gates;
    public Block[] Blocks => _blocks;
    public Tick[] Ticks => _ticks;
    public int Height => LaneHeight * TrafficSeed.Gates.Count;
    public string Time => Flight.FormatTime(_clock.Minute);
    public double Cursor => Pixel(_clock.Minute);
    public bool ShowCursor => Cursor >= 0 && Cursor < _width;
    public bool CanExpand => _zoom > 0;
    public bool CanShrink => _zoom < _ranges.Length - 1;
    public string Day => Flight.FormatDay(_origin);
    public FocusViewModel Focus => _focus;
    private int Range => _ranges[_zoom];

    public void Earlier() => Pan(_origin - 60);
    public void Later() => Pan(_origin + 60);
    public void Now() => Pan((_clock.Minute / 60) * 60 - Range / 4);
    public void ZoomIn() => Zoom(-1);
    public void ZoomOut() => Zoom(1);

    public void Resize(double width)
    {
        if (width > 0 && double.IsFinite(width) && Math.Abs(width - _width) > 0.1)
        {
            _width = width;
            Refresh();
        }
    }

    public void BeginDrag() => _dragging = true;

    public void EndDrag()
    {
        _dragging = false;
        if (_refreshPending)
        {
            _refreshPending = false;
            Refresh();
        }
    }

    public async Task Drop(Flight flight, double deltaY)
    {
        var row = (int)flight.Gate + (int)Math.Round(deltaY / LaneHeight, MidpointRounding.AwayFromZero);
        if (row < 0 || row >= Gates.Count || !ReferenceEquals(_board.Snapshot.Get(flight.Id), flight))
        {
            return;
        }

        await _focus.Select(flight);
        if ((Gate)row != flight.Gate)
        {
            await _focus.Move((Gate)row);
        }
    }

    private void Zoom(int change)
    {
        var middle = _origin + Range / 2;
        _zoom = Math.Clamp(_zoom + change, 0, _ranges.Length - 1);
        Notify(nameof(CanExpand));
        Notify(nameof(CanShrink));
        Pan(middle - Range / 2);
    }

    private void Pan(int minute)
    {
        _origin = Math.Clamp(minute, 0, TrafficSeed.Days * TrafficSeed.MinutesPerDay - Range);
        Refresh();
    }

    private double Pixel(int minute) => (minute - _origin) * _width / Range;

    internal void Refresh(bool follow = false)
    {
        // Replacing the items while a Thumb owns the pointer cancels the gesture.
        if (_dragging)
        {
            _refreshPending = true;
            return;
        }

        var current = _focus.Current;
        if (follow && (current.End <= _origin || current.Start >= _origin + Range))
        {
            _origin = Math.Clamp(current.Start - 30, 0, TrafficSeed.Days * TrafficSeed.MinutesPerDay - Range);
        }

        var blocks = new List<Block>();
        foreach (var gate in Gates)
        {
            foreach (var flight in _board.Snapshot.Range(gate, _origin, _origin + Range))
            {
                var x = Math.Max(0, Pixel(flight.Start)) + 1;
                var end = Math.Min(_width, Pixel(flight.End)) - 1;
                if (end > x)
                {
                    blocks.Add(new Block(flight, x, (int)gate * LaneHeight + 3, end - x,
                        flight.Id == current.Id, flight.End <= _clock.Minute, flight.Start > _clock.Minute,
                        flight.Start <= _clock.Minute && flight.End > _clock.Minute &&
                        flight.End - _clock.Minute <= 22));
                }
            }
        }

        var step = _width >= 900 ? 30 : 60;
        var ticks = new List<Tick>();
        for (var minute = _origin; minute < _origin + Range; minute += step)
        {
            var x = Pixel(minute);
            ticks.Add(new Tick(x,
                ShowCursor && Math.Abs(x + 18 - Cursor) < 52 ? string.Empty : Flight.FormatTime(minute)));
        }

        Set(ref _ticks, ticks.ToArray(), nameof(Ticks));
        Set(ref _blocks, blocks.ToArray(), nameof(Blocks));
        Notify(nameof(Cursor));
        Notify(nameof(ShowCursor));
        Notify(nameof(Time));
        Notify(nameof(Day));
    }
}

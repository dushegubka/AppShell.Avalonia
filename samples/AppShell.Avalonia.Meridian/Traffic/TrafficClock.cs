namespace AppShell.Avalonia.Meridian.Traffic;

using System.ComponentModel;
using global::AppShell.Avalonia.Meridian.Planning;

public sealed class TrafficClock : INotifyPropertyChanged, IDisposable
{
    private const string Format = "HH:mm:ss";
    private readonly TimeProvider _time;
    private readonly DispatchBoard _board;
    private long _stamp;
    private double _seconds = TrafficSeed.OpeningMinute * 60;

    public TrafficClock(DispatchBoard board, TimeProvider time)
    {
        _board = board;
        _time = time;
        _stamp = _time.GetTimestamp();
        _board.PropertyChanged += OnConnection;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public string Display => TimeOnly.FromTimeSpan(TimeSpan.FromSeconds(_seconds % 86400))
        .ToString(Format, System.Globalization.CultureInfo.InvariantCulture);

    public string Date => Flight.FormatDay(Minute);
    public int Minute => (int)(_seconds / 60);
    public double VehicleX => 80 + Math.Abs(_seconds * 4 % 1300 - 650);
    public double ShuttleX => 128 + Math.Abs(_seconds * 6 % 1200 - 600);
    public bool Paused { get; private set; }

    public void Pause()
    {
        Tick();
        Paused = !Paused;
        Changed(nameof(Paused));
    }

    public void Tick()
    {
        var stamp = _time.GetTimestamp();
        var elapsed = _time.GetElapsedTime(_stamp, stamp);
        _stamp = stamp;
        if (Paused || !_board.Connected || elapsed <= TimeSpan.Zero)
        {
            return;
        }

        var minute = Minute;
        var second = (int)_seconds;
        _seconds = (_seconds + elapsed.TotalSeconds) % (TrafficSeed.Days * 86400);
        Changed(nameof(VehicleX));
        Changed(nameof(ShuttleX));
        if (second != (int)_seconds)
        {
            Changed(nameof(Display));
        }

        if (minute != Minute)
        {
            Changed(nameof(Minute));
            Changed(nameof(Date));
        }
    }

    private void OnConnection(object? sender, PropertyChangedEventArgs args)
    {
        if (args.PropertyName == nameof(DispatchBoard.Connected))
        {
            _stamp = _time.GetTimestamp();
        }
    }

    public async Task RunAsync(CancellationToken token)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(250), _time);
        try
        {
            while (await timer.WaitForNextTickAsync(token))
            {
                Tick();
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            // The final window owns the clock.
        }
    }

    private void Changed(string name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    public void Dispose() => _board.PropertyChanged -= OnConnection;
}

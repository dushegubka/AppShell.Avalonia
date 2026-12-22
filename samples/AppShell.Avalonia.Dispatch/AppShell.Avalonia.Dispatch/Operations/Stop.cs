namespace AppShell.Avalonia.Dispatch.Operations;

public readonly record struct Stop
{
    internal Stop(string station, int minute, int distance)
    {
        Station = station;
        Minute = minute;
        Distance = distance;
    }

    public string Station { get; }
    public int Minute { get; }
    public int Distance { get; }
    public string Time => Timetable.Clock(Minute);
    public string Kilometer => string.Format(Timetable.DistanceFormat, Distance);
}

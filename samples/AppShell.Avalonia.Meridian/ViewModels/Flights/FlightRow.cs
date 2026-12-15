namespace AppShell.Avalonia.Meridian.ViewModels.Flights;

using global::AppShell.Avalonia.Meridian.Traffic;

public sealed record FlightRow(Flight Flight, FlightPhase Phase, bool Selected, bool StartsGroup = false)
{
    public bool AtGate => Phase == FlightPhase.AtGate;
    public bool Departed => Phase == FlightPhase.Departed;
    public bool Boarding => Phase == FlightPhase.Boarding;
    public bool Expected => Phase == FlightPhase.Expected;
    public string City => Flight.City;
    public int End => Flight.End;

    public static FlightRow Create(Flight flight, int minute, int current, bool group = false)
    {
        var phase = minute < flight.Start ? FlightPhase.Expected
            : minute >= flight.End ? FlightPhase.Departed
            : flight.End - minute <= 22 ? FlightPhase.Boarding
            : FlightPhase.AtGate;
        return new FlightRow(flight, phase, current == flight.Id, group);
    }
}

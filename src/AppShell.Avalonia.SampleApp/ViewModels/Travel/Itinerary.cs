namespace AppShell.Avalonia.SampleApp.ViewModels.Travel;

using System.Collections.ObjectModel;

internal sealed class Itinerary
{
    private readonly ObservableCollection<string> _flights = [];
    public IReadOnlyList<string> Flights => _flights;

    public void Add(FlightNumber flight)
    {
        if (!_flights.Contains(flight.Value))
        {
            _flights.Add(flight.Value);
        }
    }
}

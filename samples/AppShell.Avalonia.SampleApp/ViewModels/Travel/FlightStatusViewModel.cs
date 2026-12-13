namespace AppShell.Avalonia.SampleApp.ViewModels.Travel;

using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Groups;
using global::AppShell.Avalonia.Navigation.Registration;

internal sealed class FlightStatusViewModel
{
    private readonly ShellPageInput<FlightNumber> _input;

    private readonly ShellGroupState<Itinerary> _itinerary;
    private readonly TravelWorkflow _travel;

    public FlightStatusViewModel(ShellPageInput<FlightNumber> input, ShellGroupState<Itinerary> itinerary,
        TravelWorkflow travel)
    {
        _input = input;
        _itinerary = itinerary;
        _travel = travel;
    }

    public IReadOnlyList<string> Flights => _itinerary.Value.Flights;
    public void Visit() => _itinerary.Value.Add(Flight);
    public Task<NavigationResult> AddConnectionAsync() => _travel.AddConnectionAsync(_itinerary.Group);

    public FlightNumber Flight => _input.Value;
}

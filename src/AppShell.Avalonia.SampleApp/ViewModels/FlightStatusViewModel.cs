namespace AppShell.Avalonia.SampleApp.ViewModels;

using global::AppShell.Avalonia.Navigation;

internal readonly record struct FlightNumber
{
    public FlightNumber(string value)
    {
        Value = value;
    }

    public string Value { get; }
}

internal sealed class FlightStatusViewModel
{
    private readonly ShellPageInput<FlightNumber> _input;

    public FlightStatusViewModel(ShellPageInput<FlightNumber> input)
    {
        _input = input;
    }

    public FlightNumber Flight => _input.Value;
}

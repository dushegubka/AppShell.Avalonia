namespace AppShell.Avalonia.SampleApp.ViewModels.Travel;

internal readonly record struct FlightNumber
{
    public FlightNumber(string value)
    {
        Value = value;
    }

    public string Value { get; }
}

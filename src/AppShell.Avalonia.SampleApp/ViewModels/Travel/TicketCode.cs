namespace AppShell.Avalonia.SampleApp.ViewModels.Travel;

internal readonly record struct TicketCode
{
    public TicketCode(string value)
    {
        Value = value;
    }

    public string Value { get; }
}

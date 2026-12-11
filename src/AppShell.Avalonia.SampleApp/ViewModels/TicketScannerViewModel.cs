namespace AppShell.Avalonia.SampleApp.ViewModels;

using global::AppShell.Avalonia.Navigation;

internal enum TicketFormat
{
    Qr,
    Aztec
}

internal readonly record struct TicketCode
{
    public TicketCode(string value)
    {
        Value = value;
    }

    public string Value { get; }
}

internal sealed class TicketScannerViewModel
{
    private const string SampleTicketCode = "DEMO-TICKET-42";
    private readonly ShellPageContext<TicketFormat, TicketCode> _context;

    public TicketScannerViewModel(ShellPageContext<TicketFormat, TicketCode> context)
    {
        _context = context;
    }

    public TicketFormat Format => _context.Input;
    public TicketCode SampleTicket => new(SampleTicketCode);

    public Task<NavigationResult> AcceptSampleAsync() => _context.CompleteAsync(SampleTicket);
}

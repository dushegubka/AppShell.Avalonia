namespace AppShell.Avalonia.SampleApp.ViewModels.Travel;

using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Contracts;

internal sealed class TicketScannerViewModel
{
    private const string SampleTicketCode = "DEMO-TICKET-42";
    private readonly PageContext<TicketFormat, TicketCode> _context;

    public TicketScannerViewModel(PageContext<TicketFormat, TicketCode> context)
    {
        _context = context;
    }

    public TicketFormat Format => _context.Input;
    public TicketCode SampleTicket => new(SampleTicketCode);

    public Task<NavigationResult> AcceptSampleAsync() => _context.CompleteAsync(SampleTicket);
}

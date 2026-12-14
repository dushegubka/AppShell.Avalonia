namespace AppShell.Avalonia.Tests.Navigation.ViewModels.Support;

using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Contracts;

internal sealed class TicketScannerViewModel
{
    private readonly PageContext<string, int> _context;

    public TicketScannerViewModel(PageContext<string, int> context)
    {
        _context = context;
    }

    public string Format => _context.Input;

    public Task<NavigationResult> AcceptAsync(int ticket) => _context.CompleteAsync(ticket);
}

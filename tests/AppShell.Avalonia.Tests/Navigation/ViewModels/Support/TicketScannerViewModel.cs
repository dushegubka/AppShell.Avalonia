namespace AppShell.Avalonia.Tests.Navigation.ViewModels.Support;

using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Results;

internal sealed class TicketScannerViewModel
{
    private readonly ShellPageContext<string, int> _context;

    public TicketScannerViewModel(ShellPageContext<string, int> context)
    {
        _context = context;
    }

    public string Format => _context.Input;

    public Task<NavigationResult> AcceptAsync(int ticket) => _context.CompleteAsync(ticket);
}

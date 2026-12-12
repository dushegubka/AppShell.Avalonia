namespace AppShell.Avalonia.Tests.Navigation.ViewModels.Support;

using global::AppShell.Avalonia.Navigation;
using global::Avalonia.Controls;

[AppShellPage<TicketScannerViewModel>]
internal sealed class TicketScannerPage : ContentPage
{
    public TicketScannerPage(TicketScannerViewModel model)
    {
        DataContext = model;
    }
}

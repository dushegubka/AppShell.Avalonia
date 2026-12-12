namespace AppShell.Avalonia.Tests.Navigation.ViewModels.Support;

using global::Avalonia.Controls;
using global::AppShell.Avalonia.Navigation.Registration;

[AppShellPage<TicketScannerViewModel>]
internal sealed class TicketScannerPage : ContentPage
{
    public TicketScannerPage(TicketScannerViewModel model)
    {
        DataContext = model;
    }
}

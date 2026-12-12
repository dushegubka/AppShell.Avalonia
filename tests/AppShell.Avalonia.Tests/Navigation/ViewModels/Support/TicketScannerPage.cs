namespace AppShell.Avalonia.Tests.Navigation.ViewModels.Support;

using global::Avalonia.Controls;
using global::AppShell.Avalonia.Navigation.DeepLinks;
using global::AppShell.Avalonia.Navigation.Registration;

[DeepLink("travel://scanner/{format}")]
[AppShellPage<TicketScannerViewModel>]
internal sealed class TicketScannerPage : ContentPage
{
    public TicketScannerPage(TicketScannerViewModel model)
    {
        DataContext = model;
    }
}

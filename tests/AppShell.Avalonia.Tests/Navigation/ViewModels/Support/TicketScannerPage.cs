namespace AppShell.Avalonia.Tests.Navigation.ViewModels.Support;

using global::Avalonia.Controls;
using global::AppShell.Avalonia.Navigation.DeepLinks;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Registration;

[DeepLink("travel://scanner/{format}", DuplicatePolicy = ShellPageDuplicatePolicy.Reject)]
[AppShellPage<TicketScannerViewModel>]
internal sealed class TicketScannerPage : ContentPage
{
    public TicketScannerPage(TicketScannerViewModel viewModel)
    {
        DataContext = viewModel;
    }
}

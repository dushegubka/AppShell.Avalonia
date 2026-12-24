namespace AppShell.Avalonia.SampleApp.Views;

using global::Avalonia.Controls;
using global::AppShell.Avalonia.Navigation.DeepLinks;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Registration;
using global::AppShell.Avalonia.SampleApp.ViewModels.Travel;

[DeepLink("travel://scan/{format}", DuplicatePolicy = ShellPageDuplicatePolicy.Reject)]
[AppShellPage<TicketScannerViewModel>]
internal sealed class TicketScannerPage : ContentPage
{
    private const string PageTitle = "Ticket scanner";
    private const string AcceptLabel = "Accept sample ticket";
    private const string FormatLabel = "Accepted format: ";

    public TicketScannerPage(TicketScannerViewModel viewModel)
    {
        DataContext = viewModel;
        Header = PageTitle;
        AcceptButton = new Button { Content = AcceptLabel, Classes = { "primary" } };
        AcceptButton.Click += async (_, _) => await viewModel.AcceptSampleAsync();
        var panel = new StackPanel
        {
            Classes = { "page", "form" },
            Children =
            {
                new TextBlock { Text = FormatLabel + viewModel.Format, Classes = { "hint" } },
                new TextBlock { Text = viewModel.SampleTicket.Value, Classes = { "title" } },
                AcceptButton
            }
        };
        Content = new ScrollViewer { Content = panel };
    }

    internal Button AcceptButton { get; }
}

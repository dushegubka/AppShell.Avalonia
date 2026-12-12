namespace AppShell.Avalonia.SampleApp.Views;

using global::AppShell.Avalonia.SampleApp.ViewModels.Travel;
using global::AppShell.Avalonia.Navigation;
using global::Avalonia;
using global::Avalonia.Controls;

[AppShellPage<TicketScannerViewModel>]
internal sealed class TicketScannerPage : ContentPage
{
    private const string PageTitle = "Ticket scanner";
    private const string AcceptLabel = "Accept sample ticket";
    private const string FormatLabel = "Accepted format: ";

    public TicketScannerPage(TicketScannerViewModel model)
    {
        DataContext = model;
        Header = PageTitle;
        AcceptButton = new Button { Content = AcceptLabel };
        AcceptButton.Click += async (_, _) => await model.AcceptSampleAsync();
        Content = new StackPanel
        {
            Margin = new Thickness(24),
            Spacing = 12,
            Children =
            {
                new TextBlock { Text = FormatLabel + model.Format },
                new TextBlock { Text = model.SampleTicket.Value },
                AcceptButton
            }
        };
    }

    internal Button AcceptButton { get; }
}

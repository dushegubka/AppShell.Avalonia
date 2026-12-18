namespace AppShell.Avalonia.SampleApp.Views;

using System.Globalization;
using global::Avalonia.Controls;
using global::Avalonia.Interactivity;
using global::AppShell.Avalonia.Navigation.Results;
using global::AppShell.Avalonia.Overlays.Modals;
using global::AppShell.Avalonia.Overlays.Results;
using global::AppShell.Avalonia.SampleApp.ViewModels.Travel;

internal sealed partial class TravelPage : ContentPage
{
    private const string TicketAccepted = "Accepted ticket: {0}";
    private const string TicketScanClosed = "Scan closed without a ticket";
    private const string TicketScannerUnavailable = "Ticket scanner unavailable";
    private readonly TravelWorkflow _travel;

    internal TravelPage(TravelWorkflow travel)
    {
        _travel = travel;
        InitializeComponent();
    }

    internal string? ScanStatus => TicketScanStatus.Text;

    private async void TrackFlight(object? sender, RoutedEventArgs args) => await _travel.TrackFlightAsync();

    private async void OpenFlightLink(object? sender, RoutedEventArgs args) => await _travel.OpenFlightLinkAsync();

    private async void ScanLinkedTicket(object? sender, RoutedEventArgs args) =>
        ShowScanResult(await _travel.ScanLinkedTicketAsync());

    private async void OpenDeliveryLink(object? sender, RoutedEventArgs args)
    {
        if (await _travel.OpenDeliveryLinkAsync(ModalPresentation.BottomSheet) is OverlayResult<string>.Completed saved)
        {
            LinkedAddress.Text = saved.Value;
        }
    }

    private async void ScanTicket(object? sender, RoutedEventArgs args) =>
        ShowScanResult(await _travel.ScanTicketAsync());

    private void ShowScanResult(ShellPageResult<TicketCode>? result)
    {
        TicketScanStatus.Text = result switch
        {
            ShellPageResult<TicketCode>.Completed accepted =>
                string.Format(CultureInfo.CurrentCulture, TicketAccepted, accepted.Value.Value),
            ShellPageResult<TicketCode>.Closed => TicketScanClosed,
            _ => TicketScannerUnavailable
        };
    }
}

namespace AppShell.Avalonia.SampleApp.ViewModels;

using global::AppShell.Avalonia.Navigation;
using Microsoft.Extensions.DependencyInjection;

internal sealed class TravelWorkflow
{
    private static readonly FlightNumber _sampleFlight = new("TG 422");
    private readonly IAppShellViewModelNavigation _navigation;

    public TravelWorkflow(IAppShellViewModelNavigation navigation)
    {
        _navigation = navigation;
    }

    public Task<NavigationResult> TrackFlightAsync() =>
        _navigation.PushAsync(AppShellPages.FlightStatus, _sampleFlight);

    public Task<ShellPageResult<TicketCode>> ScanTicketAsync() =>
        _navigation.PushForResultAsync(AppShellPages.TicketScanner, TicketFormat.Qr);
}

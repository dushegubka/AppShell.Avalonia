namespace AppShell.Avalonia.SampleApp.ViewModels.Travel;

using Microsoft.Extensions.DependencyInjection;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Groups;
using global::AppShell.Avalonia.Navigation.Links;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Results;

internal sealed class TravelWorkflow
{
    private static readonly FlightNumber _sampleFlight = new("TG 422");
    private const string FlightPattern = "travel://flights/{number}";
    private const string FlightFormat = "TG {0}";
    private static readonly FlightNumber _connection = new("TG 730");
    private readonly IAppShellViewModelNavigation _navigation;
    private readonly ShellDeepLinks _links;

    public TravelWorkflow(IAppShellViewModelNavigation navigation)
    {
        _navigation = navigation;
        _links = new ShellDeepLinks().Map<int>(FlightPattern, (number, token) =>
            number is > 0 and <= 9999
                ? OpenFlightAsync(new FlightNumber(string.Format(System.Globalization.CultureInfo.InvariantCulture,
                    FlightFormat, number)), new ShellPageGroup(), token)
                : Task.FromResult(NavigationResult.UnknownPage));
    }

    public Task<NavigationResult> TrackFlightAsync() =>
        OpenFlightAsync(_sampleFlight, new ShellPageGroup());

    public Task<NavigationResult> OpenLinkAsync(Uri link) => _links.OpenAsync(link);

    public Task<NavigationResult> AddConnectionAsync(ShellPageGroup group) => OpenFlightAsync(_connection, group);

    private Task<NavigationResult> OpenFlightAsync(FlightNumber flight, ShellPageGroup group,
        CancellationToken token = default) =>
        _navigation.PushAsync(AppShellPages.FlightStatus, flight, new ShellPageOptions { Group = group }, token);

    public Task<ShellPageResult<TicketCode>> ScanTicketAsync() =>
        _navigation.PushForResultAsync(AppShellPages.TicketScanner, TicketFormat.Qr);
}

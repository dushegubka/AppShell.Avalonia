namespace AppShell.Avalonia.SampleApp.ViewModels.Travel;

using Microsoft.Extensions.DependencyInjection;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Groups;
using global::AppShell.Avalonia.Navigation.DeepLinks;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Results;

internal sealed class TravelWorkflow
{
    private static readonly FlightNumber _sampleFlight = new("TG 422");
    private const string FlightPattern = "travel://flights/{number}";
    private const string NumberParameter = "number";
    private static readonly FlightNumber _connection = new("TG 730");

    private static readonly ShellPageOptions _scanOptions = new()
    {
        Key = new ShellPageKey(TicketFormat.Qr),
        DuplicatePolicy = ShellPageDuplicatePolicy.Join
    };

    private readonly IAppShellViewModelNavigation _navigation;

    public TravelWorkflow(IAppShellViewModelNavigation navigation)
    {
        _navigation = navigation;
    }

    internal static void RegisterLinks(ShellDeepLinks links) =>
        links.MapPage(FlightPattern, AppShellPages.FlightStatus,
            new DeepLinkBinding<FlightNumber>(
                static values => values.Get<FlightNumber, FlightNumberConverter>(NumberParameter),
                static (values, flight) => values.Set<FlightNumber, FlightNumberConverter>(NumberParameter, flight)),
            static _ => new ShellPageOptions { Group = new ShellPageGroup() });

    internal ShellDeepLinks Links => _navigation.DeepLinks();

    public Task<NavigationResult> TrackFlightAsync() =>
        OpenFlightAsync(_sampleFlight, new ShellPageGroup());

    public Task<NavigationResult> OpenLinkAsync(Uri link) => _navigation.OpenAsync(link);

    public Task<NavigationResult> AddConnectionAsync(ShellPageGroup group) => OpenFlightAsync(_connection, group);

    private Task<NavigationResult> OpenFlightAsync(FlightNumber flight, ShellPageGroup group,
        CancellationToken token = default) =>
        _navigation.PushAsync(AppShellPages.FlightStatus, flight, new ShellPageOptions { Group = group }, token);

    public Task<ShellPageResult<TicketCode>> ScanTicketAsync() =>
        _navigation.PushForResultAsync(AppShellPages.TicketScanner, TicketFormat.Qr, _scanOptions);
}

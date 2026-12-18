namespace AppShell.Avalonia.SampleApp.ViewModels.Travel;

using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Groups;
using global::AppShell.Avalonia.Navigation.DeepLinks;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Results;
using global::AppShell.Avalonia.Overlays.Modals;
using global::AppShell.Avalonia.Overlays.Results;

internal sealed class TravelWorkflow
{
    private static readonly FlightNumber _sampleFlight = new("TG 422");
    private const string FlightPattern = "travel://flights/{number}";
    private const string NumberParameter = "number";
    private static readonly FlightNumber _connection = new("TG 730");

    private static readonly Uri _deliveryLink = new("shop://delivery/42%20Market%20Street");
    private static readonly Uri _flightLink = new("travel://flights/501");

    private static readonly PageOptions _scanOptions = new()
    {
        Key = new ShellPageKey(TicketFormat.Qr),
        DuplicatePolicy = ShellPageDuplicatePolicy.Join
    };

    private readonly INavigator _navigation;

    public TravelWorkflow(INavigator navigation)
    {
        _navigation = navigation;
    }

    internal static void RegisterLinks(ShellDeepLinks links) =>
        links.MapPage(FlightPattern, AppShellPages.FlightStatus,
            new DeepLinkBinding<FlightNumber>(
                static values => values.Get<FlightNumber, FlightNumberConverter>(NumberParameter),
                static (values, flight) => values.Set<FlightNumber, FlightNumberConverter>(NumberParameter, flight)),
            static _ => new PageOptions { Group = new ShellPageGroup() });

    public Task<NavigationResult> TrackFlightAsync() =>
        OpenFlightAsync(_sampleFlight, new ShellPageGroup());

    public Task<NavigationResult> OpenFlightLinkAsync() => _navigation.OpenAsync(_flightLink);

    public async Task<ShellPageResult<TicketCode>?> ScanLinkedTicketAsync()
    {
        var links = _navigation.Links;
        var uri = links.CreateUri(AppShellPages.TicketScanner, TicketFormat.Aztec);
        var result = await links.OpenForResultAsync<TicketCode>(uri);
        return result.Page;
    }

    public async Task<OverlayResult<string>?> OpenDeliveryLinkAsync(ModalPresentation presentation)
    {
        var links = _navigation.Links.Present(AppShellOverlays.DeliveryAddress, presentation);
        var result = await links.OpenForResultAsync<string>(_deliveryLink);
        return result.Form;
    }

    public Task<NavigationResult> AddConnectionAsync(ShellPageGroup group) => OpenFlightAsync(_connection, group);

    private Task<NavigationResult> OpenFlightAsync(FlightNumber flight, ShellPageGroup group,
        CancellationToken token = default) =>
        _navigation.PushAsync(AppShellPages.FlightStatus, flight, new PageOptions { Group = group }, token);

    public Task<ShellPageResult<TicketCode>> ScanTicketAsync() =>
        _navigation.PushForResultAsync(AppShellPages.TicketScanner, TicketFormat.Qr, _scanOptions);
}

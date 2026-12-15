namespace AppShell.Avalonia.Meridian.ViewModels;

using System.ComponentModel;
using global::AppShell.Avalonia.Overlays.Results;
using global::AppShell.Avalonia.Lifecycle;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Sections;
using global::AppShell.Avalonia.Navigation.DeepLinks;
using global::AppShell.Avalonia.Meridian.Planning;
using global::AppShell.Avalonia.Meridian.Traffic;
using Apron;
using Flights;
using Timeline;

public sealed class WorkspaceViewModel : IDisposable
{
    private readonly INavigator _navigation;
    internal static readonly ShellSectionId OverviewId = new("overview");
    private static readonly ShellSectionId _flights = new("flights");
    private static readonly ShellSectionId _schedule = new("schedule");
    private static readonly ShellSectionId _activity = new("activity");

    public WorkspaceViewModel(INavigator navigation, DispatchBoard board, TrafficClock clock, FocusViewModel focus,
        ApronViewModel apron, CatalogViewModel catalog, TimelineViewModel timeline)
    {
        _navigation = navigation;
        Board = board;
        Clock = clock;
        Focus = focus;
        Apron = apron;
        Catalog = catalog;
        Timeline = timeline;
        Overview.WhileCurrent(async token =>
        {
            // Let the section finish attaching the region before replacing its stack.
            await Task.Yield();
            await focus.ShowInspector(token);
        });
        Flights.WhileCurrent(catalog.Load);
        focus.PropertyChanged += OnFocus;
        clock.PropertyChanged += OnClock;
    }

    public event EventHandler? NewWindowRequested;
    public ShellLifecycle Overview { get; } = new();
    public ShellLifecycle Flights { get; } = new();
    public DispatchBoard Board { get; }
    public TrafficClock Clock { get; }
    public FocusViewModel Focus { get; }
    public ApronViewModel Apron { get; }
    public CatalogViewModel Catalog { get; }
    public TimelineViewModel Timeline { get; }
    public void NewWindow() => NewWindowRequested?.Invoke(this, EventArgs.Empty);
    public Task OpenFlights() => _navigation.SelectSectionAsync(_flights);
    public Task OpenSchedule() => _navigation.SelectSectionAsync(_schedule);
    public Task OpenActivity() => _navigation.SelectSectionAsync(_activity);
    public Task Back() => _navigation.GoBackAsync();

    public async Task ToggleLink()
    {
        Board.ToggleLink();
        if (Board.Connected)
        {
            return;
        }

        var answer = await _navigation.Toasts.ShowAsync(AppShellOverlays.Connection, Board);
        if (!Board.Connected && answer is OverlayResult<bool>.Completed { Value: true })
        {
            Board.ToggleLink();
        }
    }

    public async Task Locate(Flight flight)
    {
        if (await _navigation.SelectSectionAsync(OverviewId) == NavigationResult.Completed)
        {
            await Focus.Select(flight);
        }
    }

    public async Task Demonstrate()
    {
        await Focus.Select(Board.Snapshot.Get(TrafficSeed.FeaturedId));
        await Focus.Transfer();
    }

    public Task OpenEntry(int id)
    {
        var uri = _navigation.Links.CreateUri(AppShellPages.Dossier, id);
        return _navigation.OpenAsync(uri);
    }

    private void OnFocus(object? sender, PropertyChangedEventArgs args)
    {
        if (args.PropertyName == nameof(FocusViewModel.Current))
        {
            Refresh(true);
        }
    }

    private void OnClock(object? sender, PropertyChangedEventArgs args)
    {
        if (args.PropertyName == nameof(TrafficClock.Minute))
        {
            Refresh(false);
        }
    }

    private void Refresh(bool follow)
    {
        Apron.Refresh();
        Timeline.Refresh(follow);
        if (_navigation.Current.Section == _flights)
        {
            Catalog.Refresh();
        }
        else
        {
            Catalog.Invalidate();
        }
    }

    public void Dispose()
    {
        Clock.PropertyChanged -= OnClock;
        Focus.PropertyChanged -= OnFocus;
    }
}

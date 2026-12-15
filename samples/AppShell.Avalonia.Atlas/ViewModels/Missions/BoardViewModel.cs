namespace AppShell.Avalonia.Atlas.ViewModels.Missions;

using System.ComponentModel;
using global::AppShell.Avalonia.Lifecycle;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Overlays.Modals;
using global::AppShell.Avalonia.Overlays.Popups;
using global::AppShell.Avalonia.Overlays.Results;
using global::AppShell.Avalonia.Atlas.Fieldwork;

public sealed class BoardViewModel : Bindable, IDisposable
{
    private readonly Expedition _expedition;
    private readonly INavigator _navigation;
    private bool _canReturn;
    private MissionFilter _filter;
    private string? _query;
    private Mission[] _items;

    public BoardViewModel(Expedition expedition, INavigator navigation)
    {
        _expedition = expedition;
        _navigation = navigation;
        _items = _expedition.Search(null, MissionFilter.All);
        expedition.PropertyChanged += OnUpdated;
        // At the section root Back returns to the originating section. A filter also enables Back temporarily.
        Lifecycle.WhileCurrent(_ =>
        {
            Set(ref _canReturn, _navigation.CanGoBack, nameof(CanReturn));
            return Task.CompletedTask;
        });
        Lifecycle.Add(LifecycleOperation.WhileCurrent(SearchAsync)
            .RestartOn(this, nameof(Query))
            .Debounce(TimeSpan.FromMilliseconds(160)));
    }

    public ShellLifecycle Lifecycle { get; } = new();

    public string? Query
    {
        get => _query;
        set => Set(ref _query, value);
    }

    public bool CanReturn => _canReturn;
    public MissionFilter Filter => _filter;
    public bool HasFilter => _filter != MissionFilter.All;
    public Mission[] Items => _items;
    public bool IsEmpty => Items.Length == 0;

    public async Task FilterMissions()
    {
        var presentation = new ModalPresentation.AnchoredAdaptive(new PopupAnchorId("mission-filter"),
            700, ModalPlacement.BottomSheet, FallbackOnAnchorLoss: true);
        var result = await _navigation.Modals.ShowAsync(AppShellOverlays.Filter, _filter, presentation);
        if (result is OverlayResult<MissionFilter>.Completed choice && Set(ref _filter, choice.Value, nameof(Filter)))
        {
            Notify(nameof(HasFilter));
            Refresh();
        }
    }

    public void Reset()
    {
        Query = string.Empty;
        Set(ref _filter, MissionFilter.All, nameof(Filter));
        Notify(nameof(HasFilter));
        Refresh();
    }

    private Task SearchAsync(CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        Refresh();
        return Task.CompletedTask;
    }

    private void OnUpdated(object? sender, PropertyChangedEventArgs args)
    {
        if (args.PropertyName == nameof(Expedition.ActiveCount))
        {
            Refresh();
        }
    }

    private void Refresh()
    {
        Set(ref _items, _expedition.Search(_query, _filter), nameof(Items));
        Notify(nameof(IsEmpty));
    }

    public void Dispose() => _expedition.PropertyChanged -= OnUpdated;
}

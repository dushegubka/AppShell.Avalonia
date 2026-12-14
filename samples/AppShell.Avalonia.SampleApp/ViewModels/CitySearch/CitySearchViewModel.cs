namespace AppShell.Avalonia.SampleApp.ViewModels.CitySearch;

using System.ComponentModel;
using System.Runtime.CompilerServices;
using global::AppShell.Avalonia.Lifecycle;

public sealed class CitySearchViewModel : INotifyPropertyChanged
{
    private const string DemoFailure = "The demo rejected this search. Retry to use the same query.";
    private const string NoResults = "No matching cities";
    private const string Separator = "   ·   ";
    private static readonly string[] _cities = ["Berlin", "Kyoto", "Lisbon", "Oslo", "Seoul", "Tokyo"];
    private string _query = string.Empty;
    private bool _failNext;
    private bool _live = true;

    public CitySearchViewModel()
    {
        Section.Once(LoadCatalogAsync);
        Page.WhileActive(CountVisitAsync);
        Page.WhileCurrent(CountSelectionAsync);

        Page.Add(LifecycleOperation.Create(CountSecondsAsync)
            .While(state => state.IsActive && Live && !state.HasModalOverlay)
            .ReevaluateOn(this, nameof(Live)));

        Search = LifecycleOperation.WhileActive(SearchAsync)
            .RestartOn(this, nameof(Query))
            .Debounce(TimeSpan.FromMilliseconds(300));

        Page.Add(Search);
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    public ShellLifecycle Section { get; } = new();
    public ShellLifecycle Page { get; } = new();
    public LifecycleOperation Search { get; }
    public int Loads { get; private set; }
    public int Visits { get; private set; }
    public int Selections { get; private set; }
    public int Seconds { get; private set; }
    public string Results { get; private set; } = string.Empty;

    public string Query
    {
        get => _query;
        set => Set(ref _query, value);
    }

    public bool FailNext
    {
        get => _failNext;
        set => Set(ref _failNext, value);
    }

    public bool Live
    {
        get => _live;
        set => Set(ref _live, value);
    }

    private async Task LoadCatalogAsync(CancellationToken token)
    {
        await Task.Delay(TimeSpan.FromMilliseconds(150), token);
        Loads++;
        Notify(nameof(Loads));
    }

    private Task CountVisitAsync(CancellationToken token)
    {
        Visits++;
        Notify(nameof(Visits));
        return Task.CompletedTask;
    }

    private Task CountSelectionAsync(CancellationToken token)
    {
        Selections++;
        Notify(nameof(Selections));
        return Task.CompletedTask;
    }

    private async Task CountSecondsAsync(CancellationToken token)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(1));
        while (await timer.WaitForNextTickAsync(token))
        {
            Seconds++;
            Notify(nameof(Seconds));
        }
    }

    private async Task SearchAsync(CancellationToken token)
    {
        var query = Query.Trim();
        await Task.Delay(TimeSpan.FromMilliseconds(700), token);
        if (FailNext)
        {
            FailNext = false;
            throw new InvalidOperationException(DemoFailure);
        }

        var matches = _cities.Where(city => city.Contains(query, StringComparison.OrdinalIgnoreCase));
        var results = string.Join(Separator, matches);
        Results = results.Length == 0 ? NoResults : results;
        Notify(nameof(Results));
    }

    private void Set<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
        {
            return;
        }

        field = value;
        Notify(name);
    }

    private void Notify(string? name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

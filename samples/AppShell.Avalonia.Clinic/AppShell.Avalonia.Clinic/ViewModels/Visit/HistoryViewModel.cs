namespace AppShell.Avalonia.Clinic.ViewModels.Visit;

using global::AppShell.Avalonia.Clinic.Records;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

public sealed partial class HistoryViewModel : ViewModelBase
{
    private IReadOnlyList<Entry> _all = [];
    private int _year;
    public IReadOnlyList<Period> Periods { get; private set; } = [];

    [RelayCommand]
    private void Year(int value)
    {
        _year = value == _year ? 0 : value;
        Filter();
    }

    [ObservableProperty] public partial IReadOnlyList<Entry> Items { get; private set; } = [];
    [ObservableProperty] public partial bool Visits { get; private set; }
    [ObservableProperty] public partial bool Reports { get; private set; }
    [ObservableProperty] public partial Entry? Pinned { get; private set; }

    public bool HasPinned => Pinned is not null;
    public bool All => !Reports && !Visits;
    public bool Empty => Items.Count == 0;

    public void Update(IReadOnlyList<Entry> entries, bool reset)
    {
        _all = entries;
        if (reset)
        {
            _year = 0;
            Unpin();
            ShowAll();
        }
        else
        {
            Filter();
        }
    }

    [RelayCommand]
    public void Pin(Entry entry)
    {
        if (_all.Contains(entry))
        {
            Pinned = entry;
            OnPropertyChanged(nameof(HasPinned));
        }
    }

    [RelayCommand]
    private void Unpin()
    {
        Pinned = null;
        OnPropertyChanged(nameof(HasPinned));
    }

    [RelayCommand]
    private void ShowAll()
    {
        Visits = false;
        Reports = false;
        Filter();
    }

    [RelayCommand]
    private void ShowVisits()
    {
        Visits = true;
        Reports = false;
        Filter();
    }

    [RelayCommand]
    private void ShowReports()
    {
        Reports = true;
        Visits = false;
        Filter();
    }

    private void Filter()
    {
        var entries = Visits ? _all.Where(x => x.IsVisit).ToArray() :
            Reports ? _all.Where(x => x.IsReport).ToArray() : _all;
        var years = entries.GroupBy(item => item.At.Year).OrderBy(group => group.Key).ToArray();
        if (!years.Any(group => group.Key == _year))
        {
            _year = 0;
        }

        var maximum = years.Length == 0 ? 1 : years.Max(group => group.Count());
        Periods = years.Select(group => new Period(group.Key, group.Count(), maximum, _year)).ToArray();
        Items = _year == 0 ? entries : entries.Where(item => item.At.Year == _year).ToArray();
        OnPropertyChanged(nameof(Periods));
        OnPropertyChanged(nameof(All));
        OnPropertyChanged(nameof(Empty));
    }
}

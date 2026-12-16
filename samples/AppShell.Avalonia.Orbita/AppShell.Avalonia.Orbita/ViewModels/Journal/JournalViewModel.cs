namespace AppShell.Avalonia.Orbita.ViewModels.Journal;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using global::AppShell.Avalonia.Orbita.Journal;

public sealed partial class JournalViewModel : ObservableObject
{
    private const string OrbitStarted = "Начало витка 4817";
    private const string SessionClosed = "Сеанс завершён";
    private const string OrbitNote = "Вектор-12 вышел из тени. Начат новый цикл измерений.";
    private const string StationNote = "Телеметрия принята на станции Кируна.";

    private readonly List<EntryViewModel> _entries =
    [
        new("14:12", OrbitStarted, OrbitNote),
        new("14:06", SessionClosed, StationNote)
    ];

    public JournalViewModel()
    {
        Refresh();
    }

    [ObservableProperty] public partial string? Query { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(FilterIndex))]
    public partial JournalFilter Filter { get; set; }

    [ObservableProperty] public partial bool WithChartOnly { get; set; }

    [ObservableProperty] public partial bool SearchOpen { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEmpty))]
    public partial IReadOnlyList<EntryViewModel> Entries { get; private set; } = [];

    public int FilterIndex
    {
        get => (int)Filter;
        set
        {
            if (value >= 0 && value <= (int)JournalFilter.ShiftB)
            {
                Filter = (JournalFilter)value;
            }
        }
    }

    public bool IsEmpty => Entries.Count == 0;

    partial void OnQueryChanged(string? value) => Refresh();

    partial void OnWithChartOnlyChanged(bool value) => Refresh();

    partial void OnFilterChanged(JournalFilter value) => Refresh();

    [RelayCommand]
    private void ToggleSearch()
    {
        SearchOpen = !SearchOpen;
        if (!SearchOpen)
        {
            Query = null;
        }
    }

    [RelayCommand]
    private void Reset()
    {
        Query = null;
        WithChartOnly = false;
        Filter = JournalFilter.All;
        SearchOpen = false;
    }

    public EntryViewModel Add(Observation report)
    {
        var entry = new EntryViewModel("14:32", report.Title, report.Comment, report) { IsExpanded = true };
        foreach (var item in _entries)
        {
            item.IsExpanded = false;
        }

        _entries.Insert(0, entry);
        Reset();
        Refresh();
        return entry;
    }

    public void Undo(EntryViewModel entry)
    {
        if (entry.IsMine && _entries.Remove(entry))
        {
            Refresh();
        }
    }

    private void Refresh()
    {
        var query = Query?.Trim();
        Entries = _entries.Where(entry =>
            (!WithChartOnly || entry.HasChart) &&
            (Filter == JournalFilter.All || Filter == JournalFilter.Mine && entry.IsMine ||
             Filter == JournalFilter.ShiftB && entry.Report?.Recipient == Shift.B) &&
            (string.IsNullOrEmpty(query) || entry.Title.Contains(query, StringComparison.OrdinalIgnoreCase) ||
             entry.Subject.Contains(query, StringComparison.OrdinalIgnoreCase) ||
             entry.Comment.Contains(query, StringComparison.OrdinalIgnoreCase))).ToArray();
    }
}

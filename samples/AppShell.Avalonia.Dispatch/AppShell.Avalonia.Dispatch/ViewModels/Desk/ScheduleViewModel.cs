namespace AppShell.Avalonia.Dispatch.ViewModels.Desk;

using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using global::AppShell.Avalonia.Dispatch.Operations;

public sealed partial class ScheduleViewModel : ObservableObject, IDisposable
{
    private const string WindowFormat = "{0} – {1}";
    private readonly DispatchShift _shift;
    private static readonly int[] _scales = [60, 90, 120, 180, 240];
    private int _zoom = 2;
    private int _offset;
    private int _number = 742;
    private bool _sortByDelay;

    public ScheduleViewModel(DispatchShift shift)
    {
        _shift = shift;
        _shift.Changed += OnShiftChanged;
        _shift.PropertyChanged += OnClockChanged;
        Refresh();
    }

    public TrainRun Selected => _shift.Find(_number);
    public IReadOnlyList<TrainRun> VisibleRuns { get; private set; } = [];
    public IReadOnlyList<TrainRun> Matches { get; private set; } = [];
    public IReadOnlyList<TrainRowViewModel> Rows { get; private set; } = [];
    public IReadOnlyList<TrainRowViewModel> AllRows { get; private set; } = [];
    public int Now => _shift.Now;
    public int VisibleMinutes => _scales[_zoom];
    public int WindowStart => Math.Clamp(Now - VisibleMinutes / 2 + _offset, 700, 1140 - VisibleMinutes);

    public string WindowLabel => string.Format(WindowFormat, Timetable.Clock(WindowStart),
        Timetable.Clock(WindowStart + VisibleMinutes));

    public bool CanZoomIn => _zoom > 0;
    public bool CanZoomOut => _zoom < _scales.Length - 1;
    public bool IsAll => Filter == RunFilter.All;
    public bool IsDelayed => Filter == RunFilter.Delayed;
    public bool IsMoving => Filter == RunFilter.Moving;
    public bool SortingByDelay => _sortByDelay;

    [ObservableProperty] public partial bool Expanded { get; set; }

    [RelayCommand]
    private void Expand() => Expanded = !Expanded;

    [ObservableProperty] public partial RunFilter Filter { get; set; }

    [ObservableProperty] public partial string Search { get; set; } = string.Empty;

    partial void OnSearchChanged(string value) => SearchTrains();

    partial void OnFilterChanged(RunFilter value)
    {
        FilterRows();
        OnPropertyChanged(nameof(IsAll));
        OnPropertyChanged(nameof(IsDelayed));
        OnPropertyChanged(nameof(IsMoving));
    }

    public void Select(int number)
    {
        if (!Rows.Any(row => row.Run.Number == number))
        {
            Filter = RunFilter.All;
        }

        if (_number != number)
        {
            _number = number;
            OnPropertyChanged(nameof(Selected));
            RebuildRows();
        }

        var last = WindowStart + VisibleMinutes;
        if (Selected.Start >= last - 8 || Selected.Arrival <= WindowStart + 8)
        {
            _offset = Selected.Start + Selected.Duration / 2 - Now;
            UpdateWindow();
        }
    }

    [RelayCommand]
    private void ChangeFilter(RunFilter value) => Filter = value;

    [RelayCommand]
    private void Sort()
    {
        _sortByDelay = !_sortByDelay;
        OnPropertyChanged(nameof(SortingByDelay));
        FilterRows();
    }

    [RelayCommand(CanExecute = nameof(CanZoomIn))]
    private void ZoomIn()
    {
        _zoom--;
        UpdateWindow();
    }

    [RelayCommand(CanExecute = nameof(CanZoomOut))]
    private void ZoomOut()
    {
        _zoom++;
        UpdateWindow();
    }

    [RelayCommand]
    private void Earlier() => Pan(-30);

    [RelayCommand]
    private void Later() => Pan(30);

    [RelayCommand]
    private void Center()
    {
        _offset = 0;
        UpdateWindow();
    }

    private void Pan(int minutes)
    {
        _offset = Math.Clamp(WindowStart + minutes, 700, 1140 - VisibleMinutes) + VisibleMinutes / 2 - Now;
        UpdateWindow();
    }

    private void UpdateWindow()
    {
        OnPropertyChanged(nameof(VisibleMinutes));
        OnPropertyChanged(nameof(WindowStart));
        OnPropertyChanged(nameof(WindowLabel));
        ZoomInCommand.NotifyCanExecuteChanged();
        ZoomOutCommand.NotifyCanExecuteChanged();
    }

    private void OnShiftChanged(object? sender, EventArgs e) => Refresh();

    private void Refresh()
    {
        OnPropertyChanged(nameof(Selected));
        SearchTrains();
        RebuildRows();
    }

    private void OnClockChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(DispatchShift.Now))
        {
            OnPropertyChanged(nameof(Now));
            UpdateWindow();
            RebuildRows();
        }
    }

    private void SearchTrains()
    {
        var term = Search?.Trim();
        Matches = string.IsNullOrEmpty(term)
            ? _shift.Runs
            : _shift.Runs.Where(run =>
                run.Code.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                run.Crew.Name.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                run.Route.Contains(term, StringComparison.OrdinalIgnoreCase)).ToArray();
        OnPropertyChanged(nameof(Matches));
    }

    private void RebuildRows()
    {
        AllRows = _shift.Runs.Select(run => new TrainRowViewModel(run, Now, run.Number == _number)).ToArray();
        OnPropertyChanged(nameof(AllRows));
        FilterRows();
    }

    private void FilterRows()
    {
        IEnumerable<TrainRowViewModel> rows = Filter switch
        {
            RunFilter.Delayed => AllRows.Where(row => row.Run.IsDelayed),
            RunFilter.Moving => AllRows.Where(row => row.Moving),
            RunFilter.Express => AllRows.Where(row => row.IsExpress),
            RunFilter.Regional => AllRows.Where(row => row.IsRegional),
            RunFilter.Freight => AllRows.Where(row => row.Run.Kind == ServiceKind.Freight),
            _ => AllRows
        };

        Rows = _sortByDelay
            ? rows.OrderByDescending(row => row.Run.Delay).ToArray()
            : rows as IReadOnlyList<TrainRowViewModel> ?? rows.ToArray();
        VisibleRuns = IsAll ? _shift.Runs : Rows.Select(row => row.Run).ToArray();
        OnPropertyChanged(nameof(Rows));
    }

    internal void Restore(DeskState state)
    {
        _zoom = Array.IndexOf(_scales, state.VisibleMinutes);
        if (_zoom < 0)
        {
            _zoom = 2;
        }

        _offset = state.WindowStart - Now + VisibleMinutes / 2;
        _sortByDelay = state.SortByDelay;
        _number = state.Number;
        Expanded = state.Expanded;
        Filter = state.Filter;
        OnPropertyChanged(nameof(SortingByDelay));
        Refresh();
        UpdateWindow();
    }

    public void Dispose()
    {
        _shift.Changed -= OnShiftChanged;
        _shift.PropertyChanged -= OnClockChanged;
    }
}

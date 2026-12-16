namespace AppShell.Avalonia.Orbita.ViewModels;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using global::AppShell.Avalonia.Orbita.Journal;
using global::AppShell.Avalonia.Orbita.Presentation;
using global::AppShell.Avalonia.Orbita.Telemetry;
using global::AppShell.Avalonia.Orbita.ViewModels.Journal;

public sealed partial class MainViewModel : ViewModelBase
{
    private readonly WorkspaceNavigation _navigation;

    public MainViewModel(WorkspaceNavigation navigation)
    {
        _navigation = navigation;
    }

    public IReadOnlyList<Spacecraft> Vehicles => Fleet.All;
    public JournalViewModel Journal { get; } = new();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Reading))]
    public partial Spacecraft Vehicle { get; set; } = Fleet.Vector12;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Reading))]
    [NotifyPropertyChangedFor(nameof(IsPanelB))]
    public partial SolarPanel Panel { get; set; } = SolarPanel.B;

    public PanelReading Reading => new(Vehicle, Panel);
    public bool IsPanelB => Panel == SolarPanel.B;

    [ObservableProperty] public partial bool Compare { get; set; } = true;

    [ObservableProperty] public partial bool ShortInterval { get; set; }

    public string Interval => JournalLabels.Interval;

    [RelayCommand]
    private Task AnalyzeAsync(CancellationToken token) => _navigation.AnalyzeAsync(this, token);

    [RelayCommand]
    private Task BackAsync(CancellationToken token) => _navigation.BackAsync(token);

    [RelayCommand]
    private Task HomeAsync(CancellationToken token) => _navigation.HomeAsync(token);

    [RelayCommand]
    private Task StationAsync(Spacecraft vehicle, CancellationToken token)
    {
        Vehicle = vehicle;
        return _navigation.HomeAsync(token);
    }

    [RelayCommand]
    private Task ShowJournalAsync(CancellationToken token) => _navigation.JournalAsync(token);

    [RelayCommand]
    private Task InspectAsync(SolarPanel panel, CancellationToken token)
    {
        Panel = panel;
        return _navigation.InspectAsync(this, token);
    }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ReportCommand))]
    public partial bool Editing { get; private set; }

    private bool CanEdit => !Editing;

    [RelayCommand(AllowConcurrentExecutions = true, CanExecute = nameof(CanEdit))]
    private async Task ReportAsync(CancellationToken token)
    {
        Observation? observation;
        Editing = true;
        try
        {
            observation = await _navigation.EditAsync(this, token);
        }
        finally
        {
            Editing = false;
        }

        if (observation is null)
        {
            return;
        }

        var entry = Journal.Add(observation);
        await _navigation.JournalAsync(token);
        if (await _navigation.RequestUndoAsync(entry, token))
        {
            Journal.Undo(entry);
        }
    }
}

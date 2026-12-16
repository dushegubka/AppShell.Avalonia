namespace AppShell.Avalonia.Orbita.ViewModels.Journal;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using global::AppShell.Avalonia.Orbita.Journal;
using global::AppShell.Avalonia.Overlays.Results;

public sealed partial class ReportViewModel : ObservableObject
{
    private readonly OverlayContext<PanelReading, Observation> _context;

    public ReportViewModel(OverlayContext<PanelReading, Observation> context)
    {
        _context = context;
        Kind = Events[0];
        Recipient = Shifts[1];
    }

    public PanelReading Reading => _context.Input;
    public string Interval => JournalLabels.Interval;

    public IReadOnlyList<Option<EventKind>> Events { get; } = Enum.GetValues<EventKind>()
        .Select(kind => new Option<EventKind>(kind, JournalLabels.Name(kind))).ToArray();

    public IReadOnlyList<Option<Shift>> Shifts { get; } = Enum.GetValues<Shift>()
        .Select(shift => new Option<Shift>(shift, JournalLabels.Name(shift))).ToArray();

    [ObservableProperty] public partial Option<EventKind> Kind { get; set; }

    [ObservableProperty] public partial Option<Shift> Recipient { get; set; }

    [ObservableProperty] public partial string? Comment { get; set; } = JournalLabels.Suggestion;

    [ObservableProperty] public partial bool IncludeChart { get; set; } = true;

    [RelayCommand]
    private void Submit() => _context.Complete(new Observation(Reading.Vehicle, Reading.Panel, Kind.Value,
        Recipient.Value, Comment?.Trim() ?? string.Empty, IncludeChart));

    [RelayCommand]
    private void Cancel() => _context.Cancel();
}

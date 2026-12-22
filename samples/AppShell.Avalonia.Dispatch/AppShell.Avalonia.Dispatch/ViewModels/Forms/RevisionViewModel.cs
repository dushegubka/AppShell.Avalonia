namespace AppShell.Avalonia.Dispatch.ViewModels.Forms;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using global::AppShell.Avalonia.Dispatch.Operations;
using global::AppShell.Avalonia.Overlays.Results;

public sealed partial class RevisionViewModel : ObservableObject
{
    private const string Discard = "Закрыть форму и отменить изменения?";
    private const string ReasonDefault = "Корректировка по графику движения";
    private const string OffsetForm = "+{0} мин";
    private readonly OverlayContext<TrainRun, Revision> _context;

    public RevisionViewModel(OverlayContext<TrainRun, Revision> context)
    {
        _context = context;
        Delay = Run.Delay;
        Track = Run.Track;
        Crew = Run.Crew;
        if (context.Dismissal is { } guard)
        {
            guard.CanDismissAsync = request => Changed
                ? new ValueTask<bool>(request.ConfirmAsync(Discard))
                : ValueTask.FromResult(true);
        }
    }

    public TrainRun Run => _context.Input;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(DelayText), nameof(Arrival))]
    [NotifyCanExecuteChangedFor(nameof(ReduceCommand), nameof(IncreaseCommand), nameof(SubmitCommand))]
    public partial int Delay { get; set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SubmitCommand))]
    public partial int Track { get; set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SubmitCommand))]
    public partial Crew Crew { get; set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SubmitCommand))]
    public partial string Reason { get; set; } = ReasonDefault;

    public string DelayText => string.Format(OffsetForm, Delay);
    public string Arrival => Timetable.Clock(Run.Departure + Run.Duration + Delay);
    private bool Changed => Delay != Run.Delay || Track != Run.Track || Crew != Run.Crew || Reason != ReasonDefault;
    private bool CanSubmit => Changed && !string.IsNullOrWhiteSpace(Reason);
    private bool CanReduce => Delay > 0;
    private bool CanIncrease => Delay < 60;

    [RelayCommand(CanExecute = nameof(CanReduce))]
    private void Reduce() => Delay--;

    [RelayCommand(CanExecute = nameof(CanIncrease))]
    private void Increase() => Delay++;

    [RelayCommand]
    private void NextTrack() => Track = Track % 4 + 1;

    [RelayCommand]
    private async Task PickCrewAsync(CancellationToken token)
    {
        var result = await _context.ShowChildAsync(AppShellOverlays.CrewPicker, Crew.Id, token);
        if (result is OverlayResult<Crew>.Completed chosen)
        {
            Crew = chosen.Value;
        }
    }

    [RelayCommand(CanExecute = nameof(CanSubmit))]
    private void Submit() => _context.Complete(new Revision(Run, Delay, Track, Crew, Reason.Trim()));

    [RelayCommand]
    private void Close() => _context.Cancel();
}

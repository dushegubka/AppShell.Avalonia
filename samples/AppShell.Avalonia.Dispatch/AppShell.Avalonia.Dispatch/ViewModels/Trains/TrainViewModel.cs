namespace AppShell.Avalonia.Dispatch.ViewModels.Trains;

using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using global::AppShell.Avalonia.Dispatch.Operations;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Results;
using global::AppShell.Avalonia.Overlays.Results;
using global::AppShell.Avalonia.Navigation.Sections;
using global::AppShell.Avalonia.Navigation.Session;
using global::AppShell.Avalonia.Navigation.State;

public sealed partial class TrainViewModel : ObservableObject, IDisposable, IRestorable<int>
{
    private const string Outdated = "Рейс изменился. Откройте отметку повторно.";
    private const string ProgressFormat = "{0} из {1} км";
    private const string Ahead = "До прибытия";
    private const string Scheduled = "До отправления";
    private const string Arrived = "Прибыл";
    private const string Minutes = "{0} мин";
    private const string Pinned = "Контрольная точка";
    private const string Following = "Следующая станция";
    private const string End = "Конечная станция";
    private const string SpeedFormat = "{0} км/ч";
    private const string WaitForReview = "Перейти к заявкам";
    private const string EditTitle = "Изменить график";
    private const string StartTitle = "Станция отправления";
    private readonly INavigator _navigator;
    private readonly RevisionWorkflow _editor;
    private readonly int _number;
    private int? _pin;

    public TrainViewModel(PageContext<int> context, DispatchShift shift, INavigator navigator,
        AppShellSession session, RevisionWorkflow editor)
    {
        Shift = shift;
        Session = session;
        _number = context.Input;
        _navigator = navigator;
        _editor = editor;
        shift.Changed += OnChange;
        shift.PropertyChanged += OnTime;
        _navigator.Changed += OnNavigation;
    }

    public DispatchShift Shift { get; }
    public AppShellSession Session { get; }
    public TrainRun Run => Shift.Find(_number);
    public bool IsPending => Shift.Pending(_number);
    public string EditLabel => IsPending ? WaitForReview : EditTitle;
    public bool Forward => _navigator.CanGoForward;
    public bool InRegion => _navigator.Parent is not null;
    public double Progress => Run.Progress(Shift.Now);

    public string Traveled =>
        string.Format(ProgressFormat, Math.Round(Progress * Timetable.Distance), Timetable.Distance);

    public string Speed => string.Format(SpeedFormat,
        Progress is > 0 and < 1 ? (int)Math.Round(Timetable.Distance * 60d / Run.Duration) : 0);

    public string Phase => Shift.Now < Run.Start ? Scheduled : Shift.Now < Run.Arrival ? Ahead : Arrived;

    public string Remaining =>
        string.Format(Minutes, Math.Max(0, (Shift.Now < Run.Start ? Run.Start : Run.Arrival) - Shift.Now));

    public Stop NextStop => _pin is { } pin
        ? Run.Stops[pin]
        : Run.Stops.FirstOrDefault(stop => stop.Minute > Shift.Now, Run.Stops[^1]);

    public string StopTitle => _pin.HasValue ? Pinned :
        Shift.Now < Run.Start ? StartTitle :
        Shift.Now >= Run.Arrival ? End : Following;

    public bool HasPin => _pin.HasValue;

    [RelayCommand]
    private async Task NoteAsync(CancellationToken token)
    {
        var current = Run;
        var result = await Session.Toasts.ShowAsync(AppShellOverlays.Note, current, cancellationToken: token);
        if (result is OverlayResult<string>.Completed note && !Shift.AddNote(current, note.Value))
        {
            Session.Toasts.Notify(Outdated);
        }
    }

    [RelayCommand]
    private async Task EditAsync(CancellationToken token)
    {
        if (IsPending)
        {
            await Session.Navigation.SelectSectionAsync(new ShellSectionId(DeskSections.Requests), token);
        }
        else
        {
            await _editor.EditAsync(Run, token);
        }
    }

    [RelayCommand]
    private Task ItineraryAsync(CancellationToken token) =>
        _navigator.PushAsync(AppShellPages.Itinerary, _number, PageOptions.ReuseExisting(_number), token);

    [RelayCommand]
    private Task ForwardAsync(CancellationToken token) => _navigator.GoForwardAsync(token);

    [RelayCommand]
    private Task BackAsync(CancellationToken token) => Session.Navigation.GoBackAsync(token);

    [RelayCommand]
    private async Task PinAsync(CancellationToken token)
    {
        var result = await _navigator.PushForResultAsync(AppShellPages.Checkpoint, _number, token);
        if (result is ShellPageResult<int>.Completed selected)
        {
            _pin = selected.Value;
            RefreshTime();
        }
    }

    [RelayCommand]
    private void Unpin()
    {
        _pin = null;
        RefreshTime();
    }

    private void OnNavigation(object? sender, NavigationSnapshot e) => OnPropertyChanged(nameof(Forward));

    private void OnTime(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(DispatchShift.Now))
        {
            RefreshTime();
        }
    }

    private void OnChange(object? sender, EventArgs e)
    {
        OnPropertyChanged(nameof(Run));
        OnPropertyChanged(nameof(IsPending));
        OnPropertyChanged(nameof(EditLabel));
        RefreshTime();
    }

    private void RefreshTime()
    {
        OnPropertyChanged(nameof(Progress));
        OnPropertyChanged(nameof(Traveled));
        OnPropertyChanged(nameof(Speed));
        OnPropertyChanged(nameof(Phase));
        OnPropertyChanged(nameof(Remaining));
        OnPropertyChanged(nameof(NextStop));
        OnPropertyChanged(nameof(StopTitle));
        OnPropertyChanged(nameof(HasPin));
    }

    public int Capture() => _pin ?? -1;

    public void Restore(int state)
    {
        _pin = state >= 0 && state < Run.Stops.Count ? state : null;
        RefreshTime();
    }

    public void Dispose()
    {
        NoteCommand.Cancel();
        Shift.Changed -= OnChange;
        Shift.PropertyChanged -= OnTime;
        _navigator.Changed -= OnNavigation;
    }
}

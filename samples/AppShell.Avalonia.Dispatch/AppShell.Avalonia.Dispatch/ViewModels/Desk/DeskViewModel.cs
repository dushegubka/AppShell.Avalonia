namespace AppShell.Avalonia.Dispatch.ViewModels.Desk;

using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using global::AppShell.Avalonia.Dispatch.Operations;
using global::AppShell.Avalonia.Dispatch.ViewModels.Review;
using global::AppShell.Avalonia.Lifecycle;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Events;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Regions;
using global::AppShell.Avalonia.Navigation.Sections;
using global::AppShell.Avalonia.Navigation.Session;
using global::AppShell.Avalonia.Overlays.Results;

public sealed partial class DeskViewModel : ObservableObject, IDisposable
{
    private const string CopyUnavailable = "Дождитесь окончания перехода и повторите копирование";
    private const string InspectorKey = "inspector";
    private const string Unavailable = "Не удалось открыть карточку поезда";
    private const string LinkFormat = "dispatch://train/{0}";
    private const string SessionOnly = "Окно согласования доступно на компьютере";
    private const string DeskTitle = "Пульт";
    private const string TrainsTitle = "Поезда";
    private const string RequestsTitle = "Заявки";
    private const string TeamsTitle = "Бригады";
    private const string LogTitle = "Журнал";
    private readonly IDisposable _sectionSubscription;
    private static readonly DeskCodec _codec = new();
    private bool _restoring;
    private bool _filterOpen;
    private readonly RevisionWorkflow _editor;
    private readonly TrainFilters _filters;
    private readonly IReviewWindows _windows;

    public DeskViewModel(AppShellSession session, DispatchShift shift, ScheduleViewModel schedule,
        RevisionWorkflow editor, TrainFilters filters, IReviewWindows windows, ReviewViewModel review)
    {
        Session = session;
        Shift = shift;
        Review = review;
        Schedule = schedule;
        _editor = editor;
        _filters = filters;
        _windows = windows;
        _sectionSubscription = session.NavigationEvents.Subscribe<SectionChanged>(OnSectionChanged);
        Lifecycle.Once(InitializeInspectorAsync);
        shift.PropertyChanged += ClockChanged;
    }

    public ReviewViewModel Review { get; }
    public AppShellSession Session { get; }
    public DispatchShift Shift { get; }
    public ScheduleViewModel Schedule { get; }
    public ShellLifecycle Lifecycle { get; } = new();
    public NavigationRegion Inspector { get; } = new() { ForwardLimit = 12, RestorationKey = InspectorKey };
    public bool CanOpenWindow => _windows.Available;

    [ObservableProperty] public partial bool SearchOpen { get; set; }
    [ObservableProperty] public partial bool ShiftOpen { get; set; }
    [ObservableProperty] public partial bool AlertsOpen { get; set; }
    [ObservableProperty] public partial bool EventsOpen { get; set; }
    public bool Playing => Shift.Playing;

    [ObservableProperty] public partial string SectionTitle { get; set; } = DeskTitle;

    private void OnSectionChanged(SectionChanged change)
    {
        SectionTitle = change.Current?.Value switch
        {
            DeskSections.Trains => TrainsTitle,
            DeskSections.Requests => RequestsTitle,
            DeskSections.Teams => TeamsTitle,
            DeskSections.Journal => LogTitle,
            _ => DeskTitle
        };
    }

    private void ClockChanged(object? sender, PropertyChangedEventArgs args)
    {
        if (args.PropertyName == nameof(DispatchShift.Playing))
        {
            OnPropertyChanged(nameof(Playing));
        }
    }

    private async Task InitializeInspectorAsync(CancellationToken token)
    {
        if (!_restoring && Inspector.Current.CurrentContent is null)
        {
            await Inspector.ReplaceStackAsync(AppShellPages.Train, Schedule.Selected.Number,
                new PageOptions { ActivateRegion = false }, token);
        }
    }

    [RelayCommand]
    private void Advance() => Shift.Step(1);

    [RelayCommand]
    private void Play() => Shift.TogglePlayback();

    [RelayCommand]
    private void Search()
    {
        CloseDrawers();
        Schedule.Search = string.Empty;
        SearchOpen = true;
    }

    [RelayCommand]
    private void OpenShift()
    {
        CloseDrawers();
        ShiftOpen = true;
    }

    [RelayCommand]
    private void Alerts()
    {
        CloseDrawers();
        AlertsOpen = true;
    }

    [RelayCommand]
    private void Events()
    {
        CloseDrawers();
        EventsOpen = true;
    }

    [RelayCommand]
    private void CloseDrawers() => SearchOpen = ShiftOpen = AlertsOpen = EventsOpen = false;

    // The flyout must keep its anchor enabled until dismissal.
    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task FilterAsync(CancellationToken token)
    {
        if (_filterOpen)
        {
            return;
        }

        _filterOpen = true;
        try
        {
            if (await _filters.PickAsync(Schedule.Filter, token) is OverlayResult<RunFilter>.Completed choice)
            {
                Schedule.Filter = choice.Value;
            }
        }
        finally
        {
            _filterOpen = false;
        }
    }

    [RelayCommand]
    private async Task OpenRunAsync(TrainRun train, CancellationToken token)
    {
        CloseDrawers();
        if (Session.Navigation.Current.Section?.Value != DeskSections.Board)
        {
            var status = await Session.Navigation.SelectSectionAsync(new ShellSectionId(DeskSections.Board), token);
            if (status != NavigationResult.Completed)
            {
                return;
            }
        }

        var result = await Inspector.ReplaceStackAsync(AppShellPages.Train, train.Number, token);
        if (result == NavigationResult.Completed)
        {
            Schedule.Select(train.Number);
        }
        else
        {
            Session.Toasts.Notify(Unavailable);
        }
    }

    [RelayCommand]
    private Task FindTrainAsync(int number, CancellationToken token) => OpenRunAsync(Shift.Find(number), token);

    [RelayCommand]
    private async Task OpenLinkAsync(TrainRun train, CancellationToken token)
    {
        CloseDrawers();
        var uri = new Uri(string.Format(LinkFormat, train.Number));
        if (await Session.Navigation.Links.OpenAsync(uri, token) != NavigationResult.Completed)
        {
            Session.Toasts.Notify(Unavailable);
        }
    }

    [RelayCommand]
    private Task EditAsync(TrainRun run, CancellationToken token) => _editor.EditAsync(run, token);

    [RelayCommand]
    private Task ApproveAsync(Ticket request, CancellationToken token) => _editor.ResolveAsync(request, true, token);

    [RelayCommand]
    private Task RejectAsync(Ticket request, CancellationToken token) => _editor.ResolveAsync(request, false, token);

    [RelayCommand]
    private async Task ResetAsync(CancellationToken token)
    {
        CloseDrawers();
        if (await _editor.ResetAsync(token))
        {
            Schedule.Filter = RunFilter.All;
            Schedule.CenterCommand.Execute(null);
            await OpenRunAsync(Shift.Find(742), token);
        }
    }

    [RelayCommand]
    private async Task ReviewWindowAsync(CancellationToken token)
    {
        if (_windows.Available)
        {
            await _windows.OpenAsync(token);
        }
        else
        {
            Session.Toasts.Notify(SessionOnly);
        }
    }

    [RelayCommand]
    private async Task ReviewAsync(CancellationToken token)
    {
        CloseDrawers();
        await Session.Navigation.SelectSectionAsync(new ShellSectionId(DeskSections.Requests), token);
    }

    [RelayCommand]
    private void CrewRuns(Crew crew)
    {
        Search();
        Schedule.Search = crew.Name;
    }

    internal void PrepareRestore() => _restoring = true;

    public async Task<DeskState> CaptureAsync(CancellationToken token) => new()
    {
        Number = Schedule.Selected.Number,
        TicketNumber = Review.Comparison?.Ticket.Number,
        Filter = Schedule.Filter,
        VisibleMinutes = Schedule.VisibleMinutes,
        Expanded = Schedule.Expanded,
        WindowStart = Schedule.WindowStart,
        SortByDelay = Schedule.SortingByDelay,
        Navigation = await Session.CaptureAsync(_codec, token)
    };

    public async Task<NavigationResult> RestoreAsync(DeskState state, CancellationToken token)
    {
        try
        {
            Schedule.Restore(state);
            if (state.TicketNumber is { } number && Shift.Requests.FirstOrDefault(ticket => ticket.Number == number) is
                    { } current)
            {
                Review.SelectCommand.Execute(current);
            }

            var outcome = await Session.RestoreAsync(state.Navigation, _codec, token);
            return outcome.Status;
        }
        finally
        {
            _restoring = false;
        }
    }

    [RelayCommand(CanExecute = nameof(CanOpenWindow))]
    private async Task DuplicateAsync(CancellationToken token)
    {
        CloseDrawers();
        try
        {
            var state = await CaptureAsync(token);
            await _windows.DuplicateAsync(state, token);
        }
        catch (InvalidOperationException)
        {
            Session.Toasts.Notify(CopyUnavailable);
        }
    }

    public void Dispose()
    {
        Shift.PropertyChanged -= ClockChanged;
        _sectionSubscription.Dispose();
    }
}

namespace AppShell.Avalonia.Clinic.ViewModels;

using global::AppShell.Avalonia.Clinic.Access;
using global::AppShell.Avalonia.Clinic.Operations;
using global::AppShell.Avalonia.Clinic.Records;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using global::AppShell.Avalonia.Clinic.Presentation;
using global::AppShell.Avalonia.Clinic.ViewModels.Forms;
using global::AppShell.Avalonia.Clinic.ViewModels.Visit;
using global::AppShell.Avalonia.Clinic.ViewModels.Work;
using global::AppShell.Avalonia.Navigation.Contracts;

public sealed partial class MainViewModel : ViewModelBase, IAsyncDisposable
{
    private readonly IWindows? _windows;
    private WorkListViewModel? _page;
    private bool _disposed;

    public MainViewModel(ClinicStore store, Role role, ClinicNavigation navigation, IWindows? windows)
    {
        Store = store;
        Navigation = navigation;
        _windows = windows;
        Schedule = new ScheduleViewModel(this, store);
        Editor = new VisitEditorViewModel(this, store);
        store.Changed += OnChange;
        navigation.Chart.Changed += OnChart;
        navigation.WorkspaceRegion.Changed += OnWork;
        LoadRole(role);
    }

    internal ClinicStore Store { get; }
    public ClinicNavigation Navigation { get; }
    public HistoryViewModel History { get; } = new();
    public ScheduleViewModel Schedule { get; }
    public VisitEditorViewModel Editor { get; }
    public Role Role { get; private set; }
    public Workplace User => Workplace.For(Role);
    public IReadOnlyList<MenuOption> Menu { get; private set; } = [];
    public IReadOnlyList<Job> Jobs { get; private set; } = [];
    public IReadOnlyList<Procedure> QuickActions { get; private set; } = [];
    public Patient? Person { get; private set; }
    public CaseRoute Route { get; private set; } = new(null);
    public ChartSummary Summary { get; private set; } = new(null);
    public int PatientId => Person?.Id ?? 0;
    [ObservableProperty] public partial bool Inside { get; private set; }

    public bool CanWindow => _windows is not null;
    public bool HasWork => Navigation.WorkspaceRegion.Current.CurrentContent is not null;
    public bool HasDetail => Navigation.Chart.Current.CurrentContent is not null;
    public bool HasPatient => Person is not null;
    public bool Directory => Permission.Directory(Role);
    public bool IsClinician => Role is Role.Psychiatrist or Role.Child;
    public bool IsRegistrar => Role == Role.Registrar;
    public bool FullRecord => Role is Role.Psychiatrist or Role.Child or Role.Head or Role.Commission;
    public bool CanRead => HasPatient && Role is not (Role.Registrar or Role.Archivist);
    public bool HasTasks => Jobs.Count > 0;
    public bool CanDesk => WorkspaceAccess.Allows(Role, Module.Desk);
    public bool AtDesk => (HasWork ? _page?.Module : Module.Desk) == Module.Desk;
    public bool CanPeople => WorkspaceAccess.Allows(Role, Module.People);
    public bool AtPeople => (HasWork ? _page?.Module : Module.Desk) == Module.People;
    public bool CanInbox => WorkspaceAccess.Allows(Role, Module.Inbox);
    public bool AtInbox => (HasWork ? _page?.Module : Module.Desk) == Module.Inbox;
    public bool CanObserve => WorkspaceAccess.Allows(Role, Module.Observe);
    public bool AtObserve => (HasWork ? _page?.Module : Module.Desk) == Module.Observe;
    public bool CanBoards => WorkspaceAccess.Allows(Role, Module.Boards);
    public bool AtBoards => (HasWork ? _page?.Module : Module.Desk) == Module.Boards;
    public bool CanVisits => WorkspaceAccess.Allows(Role, Module.Visits);
    public bool AtVisits => (HasWork ? _page?.Module : Module.Desk) == Module.Visits;
    public bool CanWard => WorkspaceAccess.Allows(Role, Module.Ward);
    public bool AtWard => (HasWork ? _page?.Module : Module.Desk) == Module.Ward;
    public bool CanPharmacy => WorkspaceAccess.Allows(Role, Module.Pharmacy);
    public bool AtPharmacy => (HasWork ? _page?.Module : Module.Desk) == Module.Pharmacy;
    public bool CanLaw => WorkspaceAccess.Allows(Role, Module.Law);
    public bool AtLaw => (HasWork ? _page?.Module : Module.Desk) == Module.Law;
    public bool CanPapers => WorkspaceAccess.Allows(Role, Module.Papers);
    public bool AtPapers => (HasWork ? _page?.Module : Module.Desk) == Module.Papers;
    public bool CanTeam => WorkspaceAccess.Allows(Role, Module.Team);
    public bool AtTeam => (HasWork ? _page?.Module : Module.Desk) == Module.Team;
    public bool CanMetrics => WorkspaceAccess.Allows(Role, Module.Metrics);
    public bool AtMetrics => (HasWork ? _page?.Module : Module.Desk) == Module.Metrics;
    public bool CanSync => WorkspaceAccess.Allows(Role, Module.Sync);
    public bool AtSync => (HasWork ? _page?.Module : Module.Desk) == Module.Sync;
    public bool CanAudit => WorkspaceAccess.Allows(Role, Module.Audit);
    public bool AtAudit => (HasWork ? _page?.Module : Module.Desk) == Module.Audit;
    public bool HasSchedule => Schedule.Slots.Count > 0;
    public bool Mobile { get; private set; }
    public bool Narrow { get; private set; }
    public Lane Lane { get; private set; } = Lane.Card;
    public bool ShowQueue => Directory && (!Mobile || Lane == Lane.Schedule);
    public bool ShowCard => !Narrow || Lane != Lane.Editor && (!Mobile || Lane == Lane.Card);
    public bool ShowEditor => HasPatient && (!Narrow || Lane == Lane.Editor);
    public bool HasProtocol => IsClinician && CanRead;
    public bool CanSign { get; private set; }
    public bool AtQueue => Lane == Lane.Schedule;
    public bool AtCard => Lane == Lane.Card;
    public bool AtEditor => Lane == Lane.Editor;
    public bool CanRefer => CanSign && QuickActions.Any(action => action.Step == Step.Refer);
    public bool CanSubmit => QuickActions.Any(action => action.Step == Step.SubmitBoard);
    public bool CanActions => HasPatient && QuickActions.Count != 0;

    [ObservableProperty] public partial string Feedback { get; set; } = Catalog.FirstLine;

    [ObservableProperty] public partial bool Locked { get; private set; }

    public bool ShowYears => !Mobile && !Short;
    public bool Short { get; private set; }

    public void Resize(double width, double height = 900)
    {
        var narrow = width < 1220;
        var mobile = width < 880;
        var compact = height < 650 || mobile && (height < 728 || Inside);
        if (narrow == Narrow && mobile == Mobile && compact == Short)
        {
            return;
        }

        Short = compact;
        Narrow = narrow;
        Mobile = mobile;
        ReturnToCardCommand.NotifyCanExecuteChanged();
        OnPropertyChanged(string.Empty);
    }

    private void LoadRole(Role role)
    {
        Role = role;
        Menu = Enum.GetValues<Module>().Where(item => item is not (Module.Roles or Module.Actions) &&
                                                      WorkspaceAccess.Allows(role, item))
            .Select(item => new MenuOption(item)).ToArray();
        var id = role switch
        {
            Role.Psychiatrist or Role.Head or Role.Registrar => 3,
            Role.Child => 10,
            _ => Store.Tasks(role).FirstOrDefault()?.PatientId ?? 0
        };
        LoadPatient(id);
        Feedback = Catalog.FirstLine;
    }

    private void LoadPatient(int id)
    {
        Navigation.CancelExport();
        Person = Store.Identify(Role, id);
        Lane = Lane.Card;
        Editor.Load(Role, PatientId);
        Refresh(true);
    }

    private void Refresh(bool selected = false)
    {
        Jobs = Store.Tasks(Role);
        Schedule.Refresh();
        var card = CanRead ? Store.Read(Role, PatientId) : null;
        Summary = new ChartSummary(card);
        Route = new CaseRoute(card);
        History.Update(card is null ? [] : Store.History(Role, PatientId), selected);
        QuickActions = Store.Available(Role, PatientId)
            .Where(item => item.Step is not (Step.Visit or Step.Amend)).ToArray();
        CanSign = card is { Consented: true, Attendance: Attendance.Waiting or Attendance.InProgress };
        _page?.Refresh();
        ReturnToCardCommand.NotifyCanExecuteChanged();
        OnPropertyChanged(string.Empty);
    }

    public async Task ChangeRoleAsync(Role role, CancellationToken token)
    {
        if (Locked || !Leave())
        {
            return;
        }

        await Navigation.ClearAsync(token);
        LoadRole(role);
        await HomeAsync(token);
    }

    [RelayCommand]
    public Task HomeAsync(CancellationToken token) => OpenAsync(WorkspaceAccess.Home(Role), token);

    private bool Leave()
    {
        if (Editor.Save())
        {
            return true;
        }

        Feedback = Catalog.StaleDraft;
        return false;
    }

    [RelayCommand]
    public async Task SelectAsync(int id, CancellationToken token)
    {
        if (Locked || Store.Identify(Role, id) is null || !Leave())
        {
            return;
        }

        await Navigation.ClearAsync(token);
        LoadPatient(id);
        Feedback = Catalog.FirstLine;
        if (IsRegistrar || Role == Role.Archivist)
        {
            await OpenAsync(Module.Actions, token);
        }
    }

    [RelayCommand]
    public async Task OpenAsync(Module module, CancellationToken token)
    {
        if (Locked || !WorkspaceAccess.Allows(Role, module))
        {
            return;
        }

        if (module == Module.Inside)
        {
            if (_page?.Module == Module.Menu)
            {
                await CloseWorkAsync(token);
            }

            Inside = !Inside;
            return;
        }

        if (module == Module.Desk)
        {
            await Navigation.ClearAsync(token);
            Display(Lane.Card);
            return;
        }

        var next = new WorkListViewModel(this, module);
        await Navigation.ShowAsync(next, token);
        _page?.Dispose();
        _page = next;
        next.Refresh();
        ReturnToCardCommand.NotifyCanExecuteChanged();
        OnPropertyChanged(string.Empty);
    }

    [RelayCommand]
    public async Task OpenEntryAsync(Entry entry, CancellationToken token)
    {
        if (Locked || entry.PatientId != PatientId || !Store.History(Role, PatientId).Contains(entry))
        {
            return;
        }

        await CloseWorkAsync(token);
        Display(Lane.Card);
        await Navigation.InspectAsync(new DocumentViewModel(this, entry), token);
    }

    [RelayCommand]
    public void Display(Lane lane)
    {
        Lane = lane;
        ReturnToCardCommand.NotifyCanExecuteChanged();
        OnPropertyChanged(string.Empty);
    }

    private bool CanReturnToCard => !Locked && !HasWork && Narrow && Lane != Lane.Card;

    [RelayCommand(CanExecute = nameof(CanReturnToCard))]
    private void ReturnToCard() => Display(Lane.Card);

    [RelayCommand]
    private Task BackAsync(CancellationToken token) => Locked ? Task.CompletedTask : Navigation.BackAsync(token);

    [RelayCommand]
    private Task ActAsync(Step step, CancellationToken token) => EditAsync(step, token);

    [RelayCommand]
    private Task MenuAsync(CancellationToken token) => OpenAsync(Module.Menu, token);

    [RelayCommand]
    private void Lock()
    {
        Navigation.CancelExport();
        Editor.Save();
        Locked = true;
    }

    [RelayCommand]
    private void Unlock() => Locked = false;

    [RelayCommand]
    private async Task NextAsync(CancellationToken token)
    {
        if (!HasProtocol || Locked)
        {
            return;
        }

        if (Route.Assignee is { } actor)
        {
            if (_windows is not null)
            {
                _windows.Open(actor);
            }
            else
            {
                await ChangeRoleAsync(actor, token);
            }
        }
        else if (Route.Action is { } step)
        {
            await EditAsync(step, token);
        }
        else
        {
            await OpenAsync(Module.Actions, token);
        }
    }

    public void NewWindow(Role role) => _windows?.Open(role);

    public async Task EditAsync(Step? kind, CancellationToken token, string text = "", int? revision = null,
        int? reference = null)
    {
        if (Locked || kind is not (null or Step.Supply) && Person is null)
        {
            return;
        }

        var context = new EditContext
        {
            Clinic = Store, Role = Role, Patient = kind is null or Step.Supply ? null : Person,
            Version = kind == Step.Supply ? Store.Inventory.Version : revision ?? Store.Version(PatientId),
            Kind = kind, Text = text, Reference = reference
        };
        var receipt = await Navigation.EditAsync(context, token);
        if (receipt?.Success != true || _disposed || context.Role != Role)
        {
            return;
        }

        await CloseWorkAsync(token);
        if (kind is null)
        {
            await SelectAsync(receipt.PatientId, token);
        }

        Feedback = Catalog.Simulated;
        await Navigation.NotifyAsync(Catalog.Simulated, token);
    }

    public async Task CloseWorkAsync(CancellationToken token)
    {
        if (HasWork)
        {
            await Navigation.WorkspaceRegion.GoBackAsync(token);
        }
    }

    private void OnChange(object? sender, Change change)
    {
        var visible = Store.Identify(Role, PatientId);
        if (HasPatient && visible is null)
        {
            Navigation.Withdraw(PatientId);
            LoadPatient(0);
        }
        else
        {
            Person = visible;
            Editor.Updated(change);
            Refresh();
        }

        if (change.By != Role && (Jobs.Any(job => job.PatientId == change.PatientId) || change.PatientId == PatientId))
        {
            Feedback = Catalog.UpdateReceived;
        }
    }

    private void OnChart(object? sender, NavigationSnapshot snapshot)
    {
        Navigation.CancelExport();
        OnPropertyChanged(nameof(HasDetail));
    }

    private void OnWork(object? sender, NavigationSnapshot snapshot)
    {
        if (!HasWork)
        {
            _page?.Dispose();
            _page = null;
        }

        ReturnToCardCommand.NotifyCanExecuteChanged();
        OnPropertyChanged(string.Empty);
    }

    public async ValueTask DisposeAsync()
    {
        _disposed = true;
        Editor.Save();
        Store.Changed -= OnChange;
        Navigation.Chart.Changed -= OnChart;
        Navigation.WorkspaceRegion.Changed -= OnWork;
        _page?.Dispose();
        await Navigation.DisposeAsync();
    }
}

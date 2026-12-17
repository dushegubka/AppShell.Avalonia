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
using global::AppShell.Avalonia.Navigation.Panes;
using global::AppShell.Avalonia.Navigation.Windows;

public sealed partial class MainViewModel : ViewModelBase, IAsyncDisposable
{
    private readonly ShellWindows<Role>? _windows;
    private bool _disposed;

    public MainViewModel(ClinicStore store, Role role, ClinicNavigation navigation, ShellWindows<Role>? windows)
    {
        Store = store;
        Navigation = navigation;
        _windows = windows;
        QueuePane = Panes.Add(880);
        EditorPane = Panes.Add(1220);
        Schedule = new ScheduleViewModel(this, store);
        Editor = new VisitEditorViewModel(this, store);
        store.Changed += OnChange;
        navigation.Chart.Changed += OnChart;
        navigation.Session.Navigation.Changed += OnWork;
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
    public bool HasWork => Navigation.IsWorkSection;
    public bool HasDetail => Navigation.Chart.Current.CurrentContent is not null;
    public bool HasPatient => Person is not null;
    public bool Directory => Permission.Directory(Role);
    public bool IsClinician => Role is Role.Psychiatrist or Role.Child;
    public bool IsRegistrar => Role == Role.Registrar;
    public bool FullRecord => Role is Role.Psychiatrist or Role.Child or Role.Head or Role.Commission;
    public bool CanRead => HasPatient && Role is not (Role.Registrar or Role.Archivist);
    public bool HasTasks => Jobs.Count > 0;
    public bool CanPapers => WorkspaceAccess.Allows(Role, Module.Papers);
    public bool HasSchedule => Schedule.Slots.Count > 0;
    public bool Mobile { get; private set; }
    public bool Narrow { get; private set; }
    public PaneGroup Panes { get; } = new();
    public NavigationPane QueuePane { get; }
    public NavigationPane EditorPane { get; }
    public bool HasProtocol => IsClinician && CanRead;
    public bool CanSign { get; private set; }
    public bool CanRefer => CanSign && QuickActions.Any(action => action.Step == Step.Refer);
    public bool CanSubmit => QuickActions.Any(action => action.Step == Step.SubmitBoard);
    public bool CanActions => HasPatient && QuickActions.Count != 0;

    [ObservableProperty] public partial string Feedback { get; set; } = Catalog.FirstLine;

    [ObservableProperty] public partial bool Locked { get; private set; }

    public bool ShowYears => !Mobile && !Short;
    public bool Short { get; private set; }

    public void Resize(double width, double height = 900)
    {
        Panes.Resize(width);
        var narrow = width < EditorPane.MinSharedWidth;
        var mobile = width < QueuePane.MinSharedWidth;
        var compact = height < 650 || mobile && (height < 728 || Inside);
        if (narrow == Narrow && mobile == Mobile && compact == Short)
        {
            return;
        }

        Short = compact;
        Narrow = narrow;
        Mobile = mobile;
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
        Panes.Primary.Select();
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
        EditorPane.IsAvailable = HasPatient;
        QueuePane.IsAvailable = Directory;
        Navigation.Refresh();
        OnPropertyChanged(string.Empty);
    }

    public async Task ChangeRoleAsync(Role role, CancellationToken token)
    {
        if (Locked || !Leave())
        {
            return;
        }

        await Navigation.ClearAsync(token);
        Navigation.Chart.Changed -= OnChart;
        await Navigation.ResetChartAsync();
        Navigation.Chart.Changed += OnChart;
        LoadRole(role);
        Navigation.Configure(this);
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

        var role = Role;
        if (await Navigation.SelectAsync(Module.Desk, token) != NavigationResult.Completed ||
            _disposed || Locked || Role != role || Navigation.SelectedModule != Module.Desk)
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
            if (Navigation.SelectedModule == Module.Menu)
            {
                await CloseWorkAsync(token);
            }

            Inside = !Inside;
            return;
        }

        await Navigation.SelectAsync(module, token);
    }

    [RelayCommand]
    public async Task OpenEntryAsync(Entry entry, CancellationToken token)
    {
        if (Locked || entry.PatientId != PatientId || !Store.History(Role, PatientId).Contains(entry))
        {
            return;
        }

        var role = Role;
        if (await Navigation.SelectAsync(Module.Desk, token) != NavigationResult.Completed ||
            _disposed || Locked || Role != role || Navigation.SelectedModule != Module.Desk)
        {
            return;
        }

        if (entry.PatientId != PatientId || !Store.History(Role, PatientId).Contains(entry))
        {
            return;
        }

        Panes.Primary.Select();
        await Navigation.InspectAsync(new DocumentViewModel(this, entry), token);
    }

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
            await Navigation.BackAsync(token);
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
        Navigation.Refresh();
        OnPropertyChanged(nameof(HasWork));
    }

    public async ValueTask DisposeAsync()
    {
        _disposed = true;
        Editor.Save();
        Store.Changed -= OnChange;
        Navigation.Chart.Changed -= OnChart;
        Navigation.Session.Navigation.Changed -= OnWork;
        await Navigation.DisposeAsync();
    }
}

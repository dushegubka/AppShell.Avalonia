namespace AppShell.Avalonia.Clinic.ViewModels.Work;

using global::AppShell.Avalonia.Clinic.Access;
using global::AppShell.Avalonia.Clinic.Operations;
using global::AppShell.Avalonia.Clinic.Simulation;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

public sealed partial class WorkListViewModel : ViewModelBase, IDisposable
{
    private const string DirectoryHint = "ФИО, номер карты, демо-код полиса или СНИЛС";
    private const string FilterHint = "Найти в списке";
    private const string DemoMode = "Смена рабочего места · доступно только в демо";
    private const string LimitHint = "100 000 учебных карт · показано до 80 совпадений с учётом доступа";
    private const string ArchiveHint = "Только учебные документы · демонстрационные подписи";
    private const string TraceHint = "События этой сессии · без содержимого карт";
    private const string AuditHint = "Последние 4 096 событий в памяти · без текста документов";

    private const string TestInfo =
        "Признаки и решения вносит специалист. Автоматического установления наблюдения нет.";

    private const string StaffInfo = "15 подразделений · 40 участков. Заведующий может оформить отпуск с замещением.";
    private const string RoleInfo = "Демонстрационная смена · выберите рабочее место";
    private readonly MainViewModel _desk;
    private readonly Role _role;
    private readonly CancellationTokenSource _stop = new();

    public WorkListViewModel(MainViewModel desk, Module module)
    {
        _desk = desk;
        _role = desk.Role;
        Module = module;
        desk.PropertyChanged += LayoutChanged;
        if (module == Module.Team)
        {
            desk.Store.Team.Changed += OnOfficeChange;
        }

        if (module == Module.Sync)
        {
            desk.Store.Exchange.Changed += OnOfficeChange;
        }
    }

    public Module Module { get; }
    public string Title => Module.Text();
    public string Placeholder => Module == Module.People ? DirectoryHint : FilterHint;

    public string Subtitle => Module switch
    {
        Module.People => LimitHint,
        Module.Roles => DemoMode,
        Module.Papers => ArchiveHint,
        Module.Inside => TraceHint,
        Module.Audit => AuditHint,
        Module.Boards or Module.Observe => TestInfo,
        Module.Team => StaffInfo,
        Module.Actions or Module.Law => _desk.Person?.Name ?? RoleInfo,
        _ => Catalog.FirstLine
    };

    public bool CanAdd => Module == Module.People && _role == Role.Registrar;
    public bool CanClose => Module != (_desk.Directory ? Module.Desk : WorkspaceAccess.Home(_role));
    public bool CanWindow => Module == Module.Roles && _desk.CanWindow;
    public bool NoResults => !Busy && Items.Count == 0;
    public bool IsRoles => Module == Module.Roles;
    private Indicators? _indicators;
    public bool IsReport => Module == Module.Metrics && !_desk.Mobile;
    public IReadOnlyList<AnnualActivity> Activity => _indicators?.Activity ?? [];
    public string DocumentCount => _indicators?.Documents.ToString("N0", DemoCalendar.Culture) ?? Catalog.Unknown;

    public MainViewModel Desk => _desk;

    [ObservableProperty] public partial string Search { get; set; } = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(NoResults))]
    public partial IReadOnlyList<WorkRow> Items { get; private set; } = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(NoResults))]
    public partial bool Busy { get; private set; }

    private void LayoutChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs args)
    {
        if (Module is Module.Actions or Module.Law)
        {
            OnPropertyChanged(nameof(Subtitle));
        }

        if (Module == Module.Metrics)
        {
            OnPropertyChanged(nameof(IsReport));
        }
    }

    private void OnOfficeChange(object? sender, EventArgs args) => Refresh();

    public void Refresh()
    {
        if (!_stop.IsCancellationRequested)
        {
            FilterCommand.Execute(null);
        }
    }

    partial void OnSearchChanged(string value) => Refresh();

    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task FilterAsync(CancellationToken token)
    {
        if (_stop.IsCancellationRequested || _desk.Role != _role)
        {
            return;
        }

        if (Module == Module.People)
        {
            using var linked = CancellationTokenSource.CreateLinkedTokenSource(_stop.Token, token);
            Busy = true;
            try
            {
                var people = await _desk.Store.Directory(_role).SearchAsync(Search, linked.Token);
                if (!linked.IsCancellationRequested && _desk.Role == _role)
                {
                    Items = ClinicalLists.People(people).ToArray();
                }
            }
            catch (OperationCanceledException) when (linked.IsCancellationRequested)
            {
            }
            finally
            {
                if (!token.IsCancellationRequested)
                {
                    Busy = false;
                }
            }

            return;
        }

        if (Module == Module.Metrics)
        {
            _indicators = _desk.Store.Statistics(_role);
            OnPropertyChanged(nameof(Activity));
            OnPropertyChanged(nameof(DocumentCount));
        }

        var rows = Module is Module.Menu or Module.Roles or Module.Team or Module.Sync or Module.Audit or
            Module.Metrics or Module.Inside or Module.Help
            ? OfficeLists.Build(_desk, Module)
            : ClinicalLists.Build(_desk, Module);
        Items = rows.Where(row => string.IsNullOrWhiteSpace(Search) ||
                                  row.Title.Contains(Search, StringComparison.OrdinalIgnoreCase) ||
                                  row.Description.Contains(Search, StringComparison.OrdinalIgnoreCase) ||
                                  row.Badge.Contains(Search, StringComparison.OrdinalIgnoreCase)).ToArray();
    }

    [RelayCommand]
    private async Task InvokeAsync(WorkRow row, CancellationToken token)
    {
        if (_role != _desk.Role || _stop.IsCancellationRequested || !Items.Contains(row))
        {
            return;
        }

        switch (row.Intent)
        {
            case Intent.Role:
                await _desk.ChangeRoleAsync(row.Role, token);
                break;
            case Intent.Patient:
                await _desk.SelectAsync(row.Id, token);
                break;
            case Intent.Action:
                if (_desk.PatientId == row.Id)
                {
                    await _desk.EditAsync(row.Step, token);
                }

                break;
            case Intent.Document when row.Document is not null:
                await _desk.OpenEntryAsync(row.Document, token);
                break;
            case Intent.Section:
                await _desk.OpenAsync(row.Destination, token);
                break;
            case Intent.Staff:
                _desk.Feedback = _desk.Store.Team.ToggleLeave(_role, row.Id).Explain();
                break;
            case Intent.Delivery:
                _desk.Feedback = _desk.Store.Exchange.Advance(_role, row.Id).Explain();
                break;
        }
    }

    [RelayCommand]
    private void NewWindow(WorkRow row) => _desk.NewWindow(row.Role);

    [RelayCommand]
    private Task AddAsync(CancellationToken token) => _desk.EditAsync(null, token);

    [RelayCommand]
    private Task CloseAsync(CancellationToken token) => _desk.CloseWorkAsync(token);

    public void Dispose()
    {
        if (!_stop.IsCancellationRequested)
        {
            _desk.PropertyChanged -= LayoutChanged;
            _desk.Store.Team.Changed -= OnOfficeChange;
            _desk.Store.Exchange.Changed -= OnOfficeChange;
            _stop.Cancel();
            _stop.Dispose();
        }
    }
}

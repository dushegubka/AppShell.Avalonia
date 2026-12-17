namespace AppShell.Avalonia.Clinic.Presentation;

using System.Windows.Input;
using global::AppShell.Avalonia.Clinic.Access;
using global::AppShell.Avalonia.Navigation.Windows;
using global::AppShell.Avalonia.Clinic.Operations;
using global::AppShell.Avalonia.Navigation.Regions;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Session;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Events;
using global::AppShell.Avalonia.Overlays.Modals;
using global::AppShell.Avalonia.Overlays.Results;
using global::AppShell.Avalonia.Clinic.ViewModels.Work;
using global::AppShell.Avalonia.Clinic.ViewModels.Visit;
using global::AppShell.Avalonia.Clinic.ViewModels.Forms;
using global::AppShell.Avalonia.Clinic.Views.Forms;
using global::AppShell.Avalonia.Clinic.ViewModels;
using global::AppShell.Avalonia.Clinic.Views.Visit;
using global::Avalonia.Controls;
using CommunityToolkit.Mvvm.ComponentModel;

public sealed class ClinicNavigation : ObservableObject, IAsyncDisposable
{
    private const string Workspace = "Раздел";
    private const string CaseHistory = "Карта";
    private const string Root = "Рабочий стол";
    private const string EntryFormat = "{0:000}   {1}  /  {2}";
    private readonly IDisposable _events;
    private ActionForm? _active;
    private CancellationTokenSource? _export;

    public CancellationToken ExportToken => (_export ??= new CancellationTokenSource()).Token;

    public void CancelExport()
    {
        var pending = _export;
        _export = null;
        pending?.Cancel();
        pending?.Dispose();
    }

    private bool _editing;
    private readonly Queue<string> _recent = [];

    private static readonly ModalPresentation _adaptive =
        new ModalPresentation.Adaptive(685, ModalPlacement.BottomSheet, ModalPlacement.Dialog);

    private readonly bool _ownsSession;
    private readonly ShellWindows<Role>? _windows;

    public ClinicNavigation(AppShellSession? session = null, ShellWindows<Role>? windows = null)
    {
        _windows = windows;
        _ownsSession = session is null;
        Session = session ?? CreateSession();
        _events = Session.NavigationEvents.Subscribe<ShellNavigationEvent>(Observe);
    }

    public IExport? Exporter { get; set; }
    public AppShellSession Session { get; }
    public static AppShellSession CreateSession() => new() { DefaultToastDuration = TimeSpan.FromSeconds(2) };
    public NavigationRegion Chart { get; private set; } = new();

    public async ValueTask ResetChartAsync()
    {
        await Chart.DisposeAsync();
        Chart = new NavigationRegion();
    }

    public ClinicSections? Sections { get; private set; }

    public Module? SelectedModule => Sections?.Current;

    public bool IsWorkSection => SelectedModule is not (null or Module.Desk);

    public void Configure(MainViewModel desk)
    {
        var previous = Sections;
        Sections = new ClinicSections(desk);
        OnPropertyChanged(nameof(Sections));
        previous?.Dispose();
    }

    public void Refresh() => Sections?.Refresh();
    private const string Idle = "готов";
    private const string Present = "открыто";
    private const string Standby = "ожидание";
    public string Phase => _editing ? Standby : Idle;
    public string ChartState => Chart.Current.CurrentContent is null ? Idle : Present;
    public string WorkState => IsWorkSection ? Present : Idle;
    public string Latest => _recent.Count == 0 ? Root : _recent.Last();
    public int EventCount { get; private set; }

    public string CurrentArea => IsWorkSection ? Workspace :
        Chart.Current.CurrentContent is not null ? CaseHistory : Root;

    public IEnumerable<string> Events => _recent.Reverse();

    private void Observe(ShellNavigationEvent change)
    {
        if (_recent.Count >= 30)
        {
            _recent.Dequeue();
        }

        var local = change as RegionNavigationEvent;
        var area = local is null ? Root : local.Source == Chart.Id ? CaseHistory : Workspace;
        _recent.Enqueue(string.Format(EntryFormat, ++EventCount, area, (local?.Event ?? change).GetType().Name));
        OnPropertyChanged(string.Empty);
    }

    internal ICommand? OpenWindowCommand => _windows?.OpenCommand;

    public Task OpenWorkplaceAsync(MainViewModel source, Role role, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        if (_windows is null)
        {
            return source.ChangeRoleAsync(role, token);
        }

        _windows.Open(role);
        return Task.CompletedTask;
    }

    public Task BackAsync(CancellationToken token) => Session.Navigation.GoBackAsync(token);

    public Task NotifyAsync(string text, CancellationToken token) =>
        Session.Toasts.ShowAsync(text, cancellationToken: token);

    public Task<NavigationResult> SelectAsync(Module module, CancellationToken token) =>
        Session.Navigation.SelectSectionAsync(ClinicSections.Address(module), token);

    public Task InspectAsync(DocumentViewModel model, CancellationToken token) =>
        Chart.ReplaceStackAsync(Page(new DocumentView { DataContext = model }), token);

    public async Task<Receipt?> EditAsync(EditContext edit, CancellationToken token)
    {
        if (_editing)
        {
            return null;
        }

        _editing = true;
        OnPropertyChanged(nameof(Phase));
        try
        {
            var answer = await Session.Modals.ShowAsync<EditContext, Receipt>(edit, context =>
            {
                _active = new ActionForm(context);
                return new ActionView { DataContext = _active };
            }, _adaptive, token);
            return answer is OverlayResult<Receipt>.Completed completed ? completed.Value : null;
        }
        finally
        {
            _editing = false;
            OnPropertyChanged(nameof(Phase));
            _active = null;
        }
    }

    public void Withdraw(int patientId) => _active?.Withdraw(patientId);

    private static ShellPageRequest Page(UserControl content)
    {
        var page = new ContentPage { Content = content };
        NavigationPage.SetHasNavigationBar(page, false);
        return new ShellPageRequest(page);
    }

    public async Task ClearAsync(CancellationToken token)
    {
        if (Chart.Current.CurrentContent is not null)
        {
            await Chart.GoBackAsync(token);
        }
    }

    public async ValueTask DisposeAsync()
    {
        CancelExport();
        _events.Dispose();
        Sections?.Dispose();
        await Chart.DisposeAsync();
        if (_ownsSession)
        {
            await Session.DisposeAsync();
        }
    }
}

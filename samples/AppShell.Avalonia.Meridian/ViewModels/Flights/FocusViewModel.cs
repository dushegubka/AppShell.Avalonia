namespace AppShell.Avalonia.Meridian.ViewModels.Flights;

using System.ComponentModel;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Regions;
using global::AppShell.Avalonia.Overlays.Modals;
using global::AppShell.Avalonia.Overlays.Results;
using global::AppShell.Avalonia.Meridian.Planning;
using global::AppShell.Avalonia.Meridian.Traffic;
using global::AppShell.Avalonia.Meridian.ViewModels.Moves;

public sealed class FocusViewModel : Bindable, IAsyncDisposable
{
    private const string Offline = "Линия отключена. Восстановите связь и повторите действие.";
    private const string Superseded = "Расписание уже изменилось. Отмена недоступна.";
    private readonly DispatchBoard _board;
    private readonly INavigator _navigation;
    private int? _inspectedId;
    private int _id = TrafficSeed.FeaturedId;

    public FocusViewModel(DispatchBoard board, INavigator navigation)
    {
        _board = board;
        _navigation = navigation;
        _board.PropertyChanged += OnBoard;
    }

    public NavigationRegion Reader { get; } = new();
    public Flight Current => _board.Snapshot.Get(_id);

    public async Task ShowInspector(CancellationToken token)
    {
        if (_inspectedId != _id)
        {
            if (await Reader.ReplaceStackAsync(AppShellPages.Summary, this, cancellationToken: token)
                != NavigationResult.Completed)
            {
                return;
            }
        }

        _inspectedId = _id;
    }

    public async Task Select(Flight flight)
    {
        if (_id != flight.Id)
        {
            _id = flight.Id;
            Notify(nameof(Current));
        }

        if (_navigation.Current.Section == WorkspaceViewModel.OverviewId && Reader.Current.CurrentContent is not null)
        {
            if (Reader.CanGoBack)
            {
                await ShowInspector(CancellationToken.None);
            }
            else
            {
                _inspectedId = _id;
            }
        }
    }

    public Task Transfer() => Move(Current.Gate == Gate.B03 ? Gate.A02 : Gate.B03);

    public async Task Move(Gate gate)
    {
        var request = new MoveInput(_id, gate);
        var answer = await _navigation.Modals.ShowAsync(AppShellOverlays.Move, request,
            new ModalPresentation.Adaptive(850, ModalPlacement.BottomSheet, ModalPlacement.Dialog));
        if (answer is not OverlayResult<Proposal>.Completed accepted)
        {
            return;
        }

        var result = await _navigation.Toasts.ShowAsync(AppShellOverlays.Undo, accepted.Value,
            duration: TimeSpan.FromSeconds(12));
        if (result is OverlayResult<bool>.Completed { Value: true })
        {
            await ReportFailure(_board.Undo(accepted.Value));
        }
    }

    public Task UndoLast() => ReportFailure(_board.UndoLatest());

    private Task ReportFailure(Decision decision) => decision switch
    {
        Decision.Offline => _navigation.Toasts.ShowAsync(Offline),
        Decision.Stale => _navigation.Toasts.ShowAsync(Superseded),
        _ => Task.CompletedTask
    };

    private void OnBoard(object? sender, PropertyChangedEventArgs args)
    {
        if (args.PropertyName == nameof(DispatchBoard.Snapshot))
        {
            Notify(nameof(Current));
        }
    }

    public async ValueTask DisposeAsync()
    {
        _board.PropertyChanged -= OnBoard;
        await Reader.DisposeAsync();
    }
}

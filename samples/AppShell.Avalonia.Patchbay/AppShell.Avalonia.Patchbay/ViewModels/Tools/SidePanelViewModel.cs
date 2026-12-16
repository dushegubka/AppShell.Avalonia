namespace AppShell.Avalonia.Patchbay.ViewModels.Tools;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using global::AppShell.Avalonia.Patchbay.Planning;
using global::AppShell.Avalonia.Patchbay.ViewModels.Planning;

public sealed partial class SidePanelViewModel : ViewModelBase
{
    private const string Inspector = "Инспектор";
    private const string Directory = "Оптические линии";
    private const string Changes = "План работ";
    private const string Help = "Управление";

    public SidePanelViewModel(MainViewModel desk)
    {
        Desk = desk;
    }

    public MainViewModel Desk { get; }
    public BoardViewModel Board => Desk.Board;
    public bool IsInspector => Tool == SideTool.Inspector;
    public bool IsLines => Tool == SideTool.Lines;
    public bool IsPlan => Tool == SideTool.Plan;
    public bool IsHelp => Tool == SideTool.Help;

    public string Title => Tool switch
    {
        SideTool.Lines => Directory,
        SideTool.Plan => Changes,
        SideTool.Help => Help,
        _ => Inspector
    };

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsInspector), nameof(IsLines), nameof(IsPlan), nameof(IsHelp), nameof(Title))]
    public partial SideTool Tool { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Filtered))]
    public partial string Filter { get; set; } = string.Empty;

    public IEnumerable<Fiber> Filtered => Board.Lines.Where(Matches);
    public IEnumerable<PlanRow> Rows => Board.Steps.Select((step, i) => new PlanRow(step, i + 1, Board.Index));

    internal void Refresh()
    {
        OnPropertyChanged(nameof(Filtered));
        OnPropertyChanged(nameof(Rows));
    }

    private bool Matches(Fiber line)
    {
        var key = Filter.Trim();
        return key.Length == 0 || line.Label.Contains(key, StringComparison.OrdinalIgnoreCase) ||
               line.A.ToString().Contains(key, StringComparison.OrdinalIgnoreCase) ||
               line.B.ToString().Contains(key, StringComparison.OrdinalIgnoreCase);
    }

    [RelayCommand]
    private void Close() => Desk.ClosePanel();

    [RelayCommand]
    private void Continue(LooseEnd draft)
    {
        Board.Resume(draft);
        Desk.ReturnToScene();
    }

    [RelayCommand]
    private async Task ShowStepAsync(PlanRow row, CancellationToken token)
    {
        Board.Jump(row.Index);
        await Desk.LocateAsync(row.Target, token);
    }

    [RelayCommand]
    private Task FindLineAsync(Fiber line, CancellationToken token) => Desk.LocateAsync(line, token);

    [RelayCommand]
    private async Task ApplyAsync(CancellationToken token)
    {
        if (!Board.CanCommit)
        {
            return;
        }

        Desk.ReturnToScene();
        if (await Desk.Navigation.ReviewAsync(Board, token) is { } version && Board.Commit(version))
        {
            await Desk.Navigation.NotifyAsync(PlanText.Committed, token);
        }
    }

    [RelayCommand]
    private void Connect()
    {
        Board.ConnectCommand.Execute(null);
        Desk.ReturnToScene();
    }

    [RelayCommand]
    private void Move()
    {
        Board.MoveCommand.Execute(null);
        Desk.ReturnToScene();
    }

    [RelayCommand]
    private void Cut()
    {
        Board.Disconnect();
        Desk.ReturnToScene();
    }

    [RelayCommand]
    private Task TraceAsync(CancellationToken token) => Desk.TraceAsync(Board.Selected, token);
}

namespace AppShell.Avalonia.Patchbay.ViewModels;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using global::AppShell.Avalonia.Patchbay.Inventory;
using global::AppShell.Avalonia.Patchbay.Planning;
using global::AppShell.Avalonia.Patchbay.Presentation;
using Planning;
using Racks;
using Tools;

public sealed partial class MainViewModel : ViewModelBase, IAsyncDisposable
{
    private readonly IWorkspaceWindows? _windows;

    public MainViewModel(PatchPlan plan, DeskNavigation navigation, IWorkspaceWindows? windows,
        Rack left, Rack right, bool rear)
    {
        Navigation = navigation;
        _windows = windows;
        Board = new BoardViewModel(plan);
        Left = new RackPaneViewModel(this, left, rear);
        Right = new RackPaneViewModel(this, right);
        Panel = new SidePanelViewModel(this);
        if (left.Index != Board.Selected.Rack || rear)
        {
            Board.Select(new PortId(left.Index, 0, 1, rear));
        }

        Board.Changed += OnBoardChanged;
    }

    public event EventHandler? LayoutChanged;
    public DeskNavigation Navigation { get; }
    public BoardViewModel Board { get; }
    public SidePanelViewModel Panel { get; }
    public RackPaneViewModel Left { get; }
    public RackPaneViewModel Right { get; }
    public RackPaneViewModel Active => RightActive ? Right : Left;
    public bool CanDetach => _windows is not null;
    public bool ShowPanel => Docked && PanelOpen;
    public IReadOnlyList<Rack> Racks => InventoryMap.Racks;
    public IReadOnlyList<Jacket> Colors { get; } = Enum.GetValues<Jacket>();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Active))]
    public partial bool RightActive { get; private set; }

    [ObservableProperty] public partial bool Compact { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowPanel))]
    public partial bool Docked { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowPanel))]
    public partial bool PanelOpen { get; private set; } = true;

    [ObservableProperty] public partial bool Isolate { get; set; }

    [ObservableProperty] public partial bool ShowCables { get; set; } = true;

    public void Resize(double width)
    {
        var wasDocked = Docked;
        Compact = width < 820;
        Docked = width >= 1190;
        if (!wasDocked && Docked)
        {
            Navigation.DismissTool();
        }

        if (Compact && !Board.Picking && !Active.Displays(Board.Selected))
        {
            AlignSelection(Active);
        }
    }

    [RelayCommand]
    public void Focus(RackPaneViewModel pane)
    {
        RightActive = pane == Right;
        if (Compact && !Board.Picking && !pane.Displays(Board.Selected))
        {
            AlignSelection(pane);
        }

        pane.Region.Activate();
        NotifyLayout();
    }

    internal void AlignSelection(RackPaneViewModel pane)
    {
        var port = Board.Selected;
        if (!pane.Displays(port))
        {
            var next = Board.Info.Peer is { } peer && pane.Displays(peer)
                ? peer
                : new PortId(pane.Rack.Index, port.Slot, port.Number, pane.Rear);
            Board.Select(next);
        }
    }

    [RelayCommand]
    private Task BackAsync(CancellationToken token) => Navigation.BackAsync(token);

    [RelayCommand]
    private Task MapAsync(CancellationToken token) => Active.OpenMapCommand.ExecuteAsync(null);

    [RelayCommand]
    private async Task SearchAsync(CancellationToken token)
    {
        var pane = Active;
        if (await Navigation.SearchAsync(pane.Rack, token) is { } rack)
        {
            await OpenRackAsync(pane, rack, token);
        }
    }

    public async Task OpenRackAsync(RackPaneViewModel pane, Rack rack, CancellationToken token)
    {
        var opposite = pane == Left ? Right : Left;
        if (rack == opposite.Rack)
        {
            await pane.DisplayAsync(pane.Rack, pane.Rear, token);
            Focus(opposite);
            await opposite.DisplayAsync(rack, opposite.Rear, token);
        }
        else
        {
            await pane.DisplayAsync(rack, false, token);
            Focus(pane);
        }
    }

    [RelayCommand]
    private async Task SwapAsync(CancellationToken token)
    {
        var selected = Board.Selected;
        var previous = Left.Rack;
        var rear = Left.Rear;
        await Left.DisplayAsync(Right.Rack, Right.Rear, token);
        await Right.DisplayAsync(previous, rear, token);
        Board.Select(selected);
        Focus(RightActive ? Left : Right);
    }

    public Task DetachAsync(RackPaneViewModel pane, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        var other = pane == Left ? Right.Rack : Left.Rack;
        if (pane.Rack == other)
        {
            other = Racks.First(rack => rack != pane.Rack);
        }

        _windows?.Open(pane.Rack, pane.Rear, other);
        return Task.CompletedTask;
    }

    public async Task PickAsync(RackPaneViewModel pane, PortId port, CancellationToken token)
    {
        Focus(pane);
        var wasPicking = Board.Picking;
        var starting = Board.Active is null;
        Board.Pick(port);
        if (wasPicking)
        {
            if (Compact && starting && Board.Active is not null)
            {
                Focus(pane == Left ? Right : Left);
            }

            return;
        }

        await ShowAsync(SideTool.Inspector, token);
    }

    public async Task TraceAsync(PortId port, CancellationToken token)
    {
        var line = Board.Describe(port).Line;
        if (line is null)
        {
            return;
        }

        var target = line.Other(port);
        ReturnToScene();
        await LocateAsync(line, token);
        Board.Select(target);
        Focus(Left.Displays(target) ? Left : Right);
    }

    public async Task LocateAsync(Fiber line, CancellationToken token)
    {
        Navigation.DismissTool();
        var first = Right.Displays(line.A) || Left.Displays(line.B) && !Left.Displays(line.A)
            ? Right
            : Left;
        var second = first == Left ? Right : Left;
        await first.DisplayAsync(InventoryMap.Racks[line.A.Rack], line.A.Rear, token);
        if (!first.Displays(line.B))
        {
            await second.DisplayAsync(InventoryMap.Racks[line.B.Rack], line.B.Rear, token);
        }

        Board.Select(line.A);
        Focus(first);
    }

    [RelayCommand]
    private Task ShowAsync(SideTool tool, CancellationToken token)
    {
        Panel.Tool = tool;
        PanelOpen = true;
        return Docked ? Task.CompletedTask : Navigation.ShowToolAsync(Panel, token);
    }

    [RelayCommand]
    private void PickColor(Jacket color) => Board.Color = color;

    public void ClosePanel()
    {
        PanelOpen = false;
        Navigation.DismissTool();
    }

    public void ReturnToScene()
    {
        Navigation.DismissTool();
        Panel.Tool = SideTool.Inspector;
    }

    [RelayCommand]
    private void Cables() => ShowCables = !ShowCables;

    [RelayCommand]
    private void ToggleIsolation()
    {
        ShowCables = true;
        Isolate = !Isolate;
    }

    partial void OnIsolateChanged(bool value) => NotifyLayout();
    partial void OnShowCablesChanged(bool value) => NotifyLayout();

    public void NotifyLayout() => LayoutChanged?.Invoke(this, EventArgs.Empty);

    private void OnBoardChanged(object? sender, EventArgs args)
    {
        Left.Refresh();
        Right.Refresh();
        Panel.Refresh();
        NotifyLayout();
    }

    public async ValueTask DisposeAsync()
    {
        Board.Changed -= OnBoardChanged;
        Board.Dispose();
        await Left.DisposeAsync();
        await Right.DisposeAsync();
    }
}

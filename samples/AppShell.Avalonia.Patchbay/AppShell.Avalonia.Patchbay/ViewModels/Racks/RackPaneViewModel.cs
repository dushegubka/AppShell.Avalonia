namespace AppShell.Avalonia.Patchbay.ViewModels.Racks;

using CommunityToolkit.Mvvm.Input;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Regions;
using global::AppShell.Avalonia.Patchbay.Inventory;

public sealed partial class RackPaneViewModel : ViewModelBase, IAsyncDisposable
{
    private const string Front = "Фронт";
    private const string Back = "Тыл";
    private const string SummaryFormat = "Занято  {0} / {1}";
    private const string TagFormat = "{0}  ·  {1}";

    public RackPaneViewModel(MainViewModel desk, Rack rack, bool rear = false)
    {
        Desk = desk;
        Rack = rack;
        Rear = rear;
        Modules = BuildModules();
        Region.Changed += Navigated;
    }

    public MainViewModel Desk { get; }
    public NavigationRegion Region { get; } = new();
    public Rack Rack { get; private set; }
    public bool UpperFloor { get; private set; }
    public IEnumerable<Rack> FloorRacks => InventoryMap.Racks.Where(rack => rack.Level == (UpperFloor ? 2 : 1));

    [RelayCommand]
    private void Floor(bool? upper)
    {
        UpperFloor = upper == true;
        OnPropertyChanged(nameof(UpperFloor));
        OnPropertyChanged(nameof(FloorRacks));
    }

    public bool Displays(PortId port) => port.Rack == Rack.Index && port.Rear == Rear;
    public bool Rear { get; private set; }
    public bool HasPage => Region.Current.CurrentContent is not null;
    public string Face => Rear ? Back : Front;
    public string Tag => string.Format(TagFormat, Rack.Hall, Rack.Purpose);
    public IReadOnlyList<ModuleViewModel> Modules { get; private set; }

    public string Usage => string.Format(SummaryFormat,
        Modules.Sum(row => row.Ports.Count(port => port.Lit)), InventoryMap.Banks * InventoryMap.Ports);

    [RelayCommand]
    private Task OpenMapAsync(CancellationToken token)
    {
        Desk.Focus(this);
        Floor(Rack.Level == 2);
        return Desk.Navigation.ShowMapAsync(this, token);
    }

    [RelayCommand]
    private Task OpenModuleAsync(ModuleViewModel module, CancellationToken token)
    {
        Desk.Focus(this);
        return Desk.Navigation.ShowModuleAsync(this, module, token);
    }

    public Task OpenPortAsync(PortViewModel port, CancellationToken token)
    {
        Desk.Focus(this);
        return Desk.Navigation.ShowPortAsync(this, port, token);
    }

    [RelayCommand]
    private async Task ChooseAsync(Rack rack, CancellationToken token)
    {
        Desk.Focus(this);
        await Desk.OpenRackAsync(this, rack, token);
    }

    [RelayCommand]
    private Task FlipAsync(CancellationToken token)
    {
        Desk.Focus(this);
        return Desk.Left.Rack == Desk.Right.Rack
            ? Desk.SwapCommand.ExecuteAsync(null)
            : DisplayAsync(Rack, !Rear, token);
    }

    [RelayCommand]
    private Task DetachAsync(CancellationToken token) => Desk.DetachAsync(this, token);

    [RelayCommand]
    private Task BackAsync(CancellationToken token) => Region.GoBackAsync(token);

    public async Task DisplayAsync(Rack rack, bool rear, CancellationToken token)
    {
        while (HasPage)
        {
            if (await Region.GoBackAsync(token) != NavigationResult.Completed)
            {
                return;
            }
        }

        if (Rack != rack || Rear != rear)
        {
            var wasSelected = Displays(Desk.Board.Selected);
            Rack = rack;
            Rear = rear;
            Modules = BuildModules();
            if (wasSelected)
            {
                Desk.AlignSelection(this);
            }

            OnPropertyChanged(string.Empty);
            Desk.NotifyLayout();
        }
    }

    internal void Refresh()
    {
        foreach (var module in Modules)
        {
            foreach (var port in module.Ports)
            {
                port.Update(Desk.Board);
            }
        }

        OnPropertyChanged(nameof(Usage));
    }

    private ModuleViewModel[] BuildModules() => Enumerable.Range(0, InventoryMap.Banks)
        .Select(index => new ModuleViewModel(this, index)).ToArray();

    private void Navigated(object? sender, NavigationSnapshot snapshot)
    {
        OnPropertyChanged(nameof(HasPage));
        Desk.NotifyLayout();
    }

    public ValueTask DisposeAsync()
    {
        Region.Changed -= Navigated;
        return Region.DisposeAsync();
    }
}

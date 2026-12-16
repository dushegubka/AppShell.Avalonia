namespace AppShell.Avalonia.Patchbay.ViewModels.Forms;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using global::AppShell.Avalonia.Overlays.Results;
using global::AppShell.Avalonia.Patchbay.Inventory;

public sealed partial class RackSearchViewModel : ViewModelBase
{
    private const string InvalidTag = "Нет такой метки. Пример кода — A-12.";
    private readonly OverlayContext<Rack, Rack> _context;

    public RackSearchViewModel(OverlayContext<Rack, Rack> context)
    {
        _context = context;
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Matches))]
    public partial string Query { get; set; } = string.Empty;

    [ObservableProperty] public partial string? Error { get; private set; }

    public IEnumerable<Rack> Matches => InventoryMap.Racks.Where(rack =>
        rack.Name.Replace("-", "").Contains(Query.Trim().Replace("-", ""), StringComparison.OrdinalIgnoreCase) ||
        rack.Purpose.Contains(Query.Trim(), StringComparison.OrdinalIgnoreCase) ||
        rack.Hall.Contains(Query.Trim(), StringComparison.OrdinalIgnoreCase));

    partial void OnQueryChanged(string value) => Error = null;

    [RelayCommand]
    private void Confirm()
    {
        var id = InventoryMap.FindRack(Query);
        if (id >= 0)
        {
            Choose(InventoryMap.Racks[id]);
            return;
        }

        Error = InvalidTag;
    }

    [RelayCommand]
    private void Choose(Rack rack) => _context.Complete(rack);

    [RelayCommand]
    private void Cancel() => _context.Cancel();
}

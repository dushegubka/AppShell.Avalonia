namespace AppShell.Avalonia.Inventory.ViewModels.Documents;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Domain;
using global::AppShell.Avalonia.Overlays.Results;

public sealed partial class PickerViewModel : ObservableObject
{
    private readonly OverlayContext<StockRow[], Product> _context;

    public PickerViewModel(OverlayContext<StockRow[], Product> context)
    {
        _context = context;
        Rows = context.Input;
    }

    [ObservableProperty] public partial StockRow[] Rows { get; private set; }
    [ObservableProperty] public partial string Search { get; set; } = string.Empty;

    partial void OnSearchChanged(string value)
    {
        var query = value?.Trim() ?? string.Empty;
        Rows = _context.Input.Where(r => r.Sku.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                                         r.Name.Contains(query, StringComparison.OrdinalIgnoreCase)).ToArray();
    }

    [RelayCommand]
    private void Choose(StockRow row) => _context.Complete(row.Item);

    [RelayCommand]
    private void Cancel() => _context.Cancel();
}

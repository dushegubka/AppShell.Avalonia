namespace AppShell.Avalonia.Inventory.ViewModels.Documents;

using CommunityToolkit.Mvvm.Input;
using Domain;
using global::AppShell.Avalonia.Overlays.Results;

public sealed partial class OperationPickerViewModel
{
    private readonly OverlayContext<Warehouse, Operation> _context;
    public OperationPickerViewModel(OverlayContext<Warehouse, Operation> context) => _context = context;

    public string Location => _context.Input.Label();

    [RelayCommand]
    private void Choose(Operation kind) => _context.Complete(kind);

    [RelayCommand]
    private void Cancel() => _context.Cancel();
}

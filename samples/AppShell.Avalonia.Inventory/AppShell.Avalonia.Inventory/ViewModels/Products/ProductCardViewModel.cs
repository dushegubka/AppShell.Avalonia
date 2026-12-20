namespace AppShell.Avalonia.Inventory.ViewModels.Products;

using CommunityToolkit.Mvvm.Input;
using Domain;
using Services;
using global::AppShell.Avalonia.Overlays.Results;

public sealed partial class ProductCardViewModel
{
    private readonly OverlayContext<Product, ProductAction> _context;

    public ProductCardViewModel(OverlayContext<Product, ProductAction> context, InventoryState state)
    {
        _context = context;
        var item = context.Input;
        Warehouses = Enum.GetValues<Warehouse>()
            .Select(w => new StockRow(item, w, state.Book.At(w, item.Id))).ToArray();
        Selected = Warehouses.Single(w => w.Warehouse == state.Location);
        Recent = state.Book.Data.Documents.Reverse().Where(d => d.Involves(state.Location) &&
                                                                d.Lines.Any(l => l.ProductId == item.Id)).Take(4)
            .Select(d => new ProductMovement(d, state.Location, item.Id)).ToArray();
    }

    public StockRow Selected { get; }
    public StockRow[] Warehouses { get; }
    public ProductMovement[] Recent { get; }

    [RelayCommand]
    private void Choose(ProductAction action) => _context.Complete(action);

    [RelayCommand]
    private void Cancel() => _context.Cancel();
}

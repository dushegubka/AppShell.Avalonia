namespace AppShell.Avalonia.Inventory.ViewModels.Products;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Domain;
using Services;
using global::AppShell.Avalonia.Overlays.Results;

public sealed partial class ProductFormViewModel : ObservableObject
{
    private const string NumberError = "Введите цены с точностью до копейки и целый минимальный остаток.";
    private readonly InventoryState _state;
    private readonly OverlayContext<Product, bool> _context;

    public ProductFormViewModel(OverlayContext<Product, bool> context, InventoryState state)
    {
        _state = state;
        _context = context;
        var item = context.Input;
        Name = item.Name;
        Sku = item.Sku;
        CategoryIndex = (int)item.Category;
        Cost = item.Id == 0 ? string.Empty : Words.Number(item.Cost);
        Price = item.Id == 0 ? string.Empty : Words.Number(item.Price);
        Minimum = item.Minimum.ToString();
        context.Dismissal!.CanDismissAsync = _ => ValueTask.FromResult(!SaveCommand.IsRunning);
    }

    public string Title => _context.Input.Id == 0 ? Words.AddItem : Words.EditItem;
    public string[] Categories { get; } = Enum.GetValues<Category>().Select(c => c.Label()).ToArray();

    [ObservableProperty] public partial string Name { get; set; }
    [ObservableProperty] public partial string Sku { get; set; }
    [ObservableProperty] public partial string Cost { get; set; }
    [ObservableProperty] public partial string Price { get; set; }
    [ObservableProperty] public partial string Minimum { get; set; }
    [ObservableProperty] public partial int CategoryIndex { get; set; }
    [ObservableProperty] public partial string Error { get; private set; } = string.Empty;

    [RelayCommand]
    private async Task SaveAsync(CancellationToken token)
    {
        if (Words.ReadPrice(Cost ?? string.Empty) is not { } cost ||
            Words.ReadPrice(Price ?? string.Empty) is not { } price ||
            !int.TryParse(Minimum, out var minimum))
        {
            Error = NumberError;
            return;
        }

        var product = _context.Input with
        {
            Name = Name, Sku = Sku, Category = (Category)CategoryIndex, Minimum = minimum, Price = price, Cost = cost
        };
        var error = await _state.CommitAsync(_state.Book.SaveProduct(product), token);
        if (error is null)
        {
            _context.Complete(true);
        }
        else
        {
            Error = error;
        }
    }

    [RelayCommand]
    private void Cancel() => _context.Cancel();
}

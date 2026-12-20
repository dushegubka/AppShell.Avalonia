namespace AppShell.Avalonia.Inventory.ViewModels;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Domain;

public sealed partial class CatalogViewModel : ObservableObject
{
    private const string AllCategories = "Все категории";
    private const string DefaultSort = "По названию";
    private const string QuantitySort = "Меньше остаток";
    private const string PriceSort = "Дороже";
    private StockRow[] _source = [];

    public Choice<Category?>[] Categories { get; } =
        [new(null, AllCategories), .. Enum.GetValues<Category>().Select(c => new Choice<Category?>(c, c.Label()))];

    public string[] SortOptions { get; } = [DefaultSort, QuantitySort, PriceSort];

    [ObservableProperty] public partial string Search { get; set; } = string.Empty;
    [ObservableProperty] public partial bool OnlyLow { get; set; }
    [ObservableProperty] public partial int CategoryIndex { get; set; }
    [ObservableProperty] public partial int SortIndex { get; set; }
    [ObservableProperty] public partial StockRow[] Rows { get; private set; } = [];

    public void Refresh(StockBook book, Warehouse warehouse)
    {
        _source = book.Data.Products.Select(p => new StockRow(p, warehouse, book.At(warehouse, p.Id))).ToArray();
        Filter();
    }

    [RelayCommand]
    private void Clear()
    {
        Search = string.Empty;
        OnlyLow = false;
        CategoryIndex = 0;
        SortIndex = 0;
    }

    partial void OnSearchChanged(string value) => Filter();
    partial void OnCategoryIndexChanged(int value) => Filter();
    partial void OnOnlyLowChanged(bool value) => Filter();
    partial void OnSortIndexChanged(int value) => Filter();

    private void Filter()
    {
        var category = CategoryIndex > 0 ? Categories[CategoryIndex].Value : null;
        var query = Search?.Trim() ?? string.Empty;
        var matches = _source.Where(r => (!OnlyLow || r.Low) && (category is null || r.Item.Category == category) &&
                                         (r.Name.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                                          r.Sku.Contains(query, StringComparison.OrdinalIgnoreCase)));
        Rows = SortIndex switch
        {
            1 => matches.OrderBy(r => r.Stock.Available).ToArray(),
            2 => matches.OrderByDescending(r => r.Item.Price).ToArray(),
            _ => matches.OrderBy(r => r.Name).ToArray()
        };
    }
}

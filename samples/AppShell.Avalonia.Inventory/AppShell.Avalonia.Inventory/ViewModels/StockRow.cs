namespace AppShell.Avalonia.Inventory.ViewModels;

using Domain;

public sealed class StockRow
{
    public StockRow(Product item, Warehouse warehouse, Position stock)
    {
        Item = item;
        Warehouse = warehouse;
        Stock = stock;
    }

    public Product Item { get; }
    public Position Stock { get; }
    public Warehouse Warehouse { get; }
    public string Location => Warehouse.Label();
    public string Name => Item.Name;
    public string Sku => Item.Sku;
    public string Category => Item.Category.Label();
    public string Price => Words.Money(Item.Price);
    public string Cost => Words.Money(Item.Cost);
    public bool Low => Stock.Available <= Item.Minimum;
    public bool Empty => Stock.Available == 0;
    public string Free => Words.Pcs(Stock.Available);
    public string Minimum => string.Format(Words.ShortageFormat, Item.Minimum);
    public string Expected => string.Format(Words.ExpectedFormat, Stock.Expected);
}

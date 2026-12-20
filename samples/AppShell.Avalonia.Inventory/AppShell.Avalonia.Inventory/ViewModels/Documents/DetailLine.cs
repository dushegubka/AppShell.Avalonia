namespace AppShell.Avalonia.Inventory.ViewModels.Documents;

using Domain;

public sealed class DetailLine
{
    private const string LineFormat = "{0} × {1}";
    private const string CountFormat = "Факт {0} шт.  ·  разница {1:+0;-0;0}";

    public DetailLine(Product product, StockLine line, Operation kind)
    {
        Item = product;
        Detail = kind == Operation.Count
            ? string.Format(CountFormat, line.Quantity, line.Delta)
            : string.Format(LineFormat, line.Quantity, Words.Money(line.Price));
        Amount = Words.Money(line.Total);
    }

    public Product Item { get; }
    public string Detail { get; }
    public string Amount { get; }
}

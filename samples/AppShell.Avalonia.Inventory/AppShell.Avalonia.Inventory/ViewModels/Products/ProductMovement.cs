namespace AppShell.Avalonia.Inventory.ViewModels.Products;

using Domain;
using Documents;

public sealed class ProductMovement
{
    private const string ChangeFormat = "{0:+0;-0;0} шт.";

    public ProductMovement(Document document, Warehouse warehouse, int product)
    {
        Entry = new EntryRow(document, warehouse);
        var delta = document.Lines.First(l => l.ProductId == product).Delta;
        Amount = document.State != DocumentState.Posted
            ? Entry.Status
            : string.Format(ChangeFormat, document.Destination == warehouse ? -delta : delta);
    }

    public EntryRow Entry { get; }
    public string Amount { get; }
}

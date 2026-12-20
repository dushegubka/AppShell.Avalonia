namespace AppShell.Avalonia.Inventory.ViewModels.Reports;

using Domain;

public sealed class SalesRank
{
    public SalesRank(Product item, decimal amount, long units, decimal peak)
    {
        Item = item;
        Amount = amount;
        Units = units;
        Percent = peak > 0 ? (double)(100 * amount / peak) : 0;
    }

    public Product Item { get; }
    public decimal Amount { get; }
    public long Units { get; }
    public double Percent { get; }
    public string Value => Words.Money(Amount);
    public string Quantity => Words.Pcs(Units);
}

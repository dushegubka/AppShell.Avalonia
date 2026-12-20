namespace AppShell.Avalonia.Inventory.ViewModels.Reports;

using Domain;

public sealed class SalesReport
{
    public SalesReport(StockBook book, Warehouse warehouse, DateOnly end, int length)
    {
        var start = end.AddDays(1 - length);
        var sales = book.Data.Documents.Where(d => d.Warehouse == warehouse && d.Kind == Operation.Sale &&
                                                   d.Date >= start.AddDays(-length) && d.Date <= end).ToArray();
        var totals = sales.GroupBy(s => s.Date).ToDictionary(g => g.Key, g => g.Sum(d => d.Total));
        Days = Enumerable.Range(0, length).Select(i => new DayAmount(start.AddDays(i),
            totals.GetValueOrDefault(start.AddDays(i)), totals.GetValueOrDefault(start.AddDays(i - length)))).ToArray();
        Revenue = Days.Sum(d => d.Amount);
        Previous = Days.Sum(d => d.Previous);
        var current = sales.Where(s => s.Date >= start).ToArray();
        var lines = current.SelectMany(s => s.Lines).ToArray();
        Profit = lines.Sum(line => line.Quantity * (line.Price - line.Cost));
        Units = lines.Sum(l => (long)l.Quantity);
        Receipts = current.Length;
        var ranking = lines.GroupBy(l => l.ProductId)
            .Select(g => new
                { Item = book.ProductById(g.Key), Total = g.Sum(l => l.Total), Units = g.Sum(l => (long)l.Quantity) })
            .OrderByDescending(l => l.Total).ToArray();
        var peak = ranking.FirstOrDefault()?.Total ?? 0;
        Leaders = ranking.Select(r => new SalesRank(r.Item, r.Total, r.Units, peak)).ToArray();
        Period = string.Format(Words.DatesFormat, Words.Date(start), Words.Date(end));
    }

    public DayAmount[] Days { get; }
    public SalesRank[] Leaders { get; }
    public decimal Revenue { get; }
    public decimal Previous { get; }
    public decimal Profit { get; }
    public long Units { get; }
    public int Receipts { get; }
    public string Period { get; }
    public string RevenueText => Words.Money(Revenue);
    public string ProfitText => Words.Money(Profit);
    public string Average => Words.Money(Receipts == 0 ? 0 : decimal.Round(Revenue / Receipts, 2));
    public string Margin => string.Format(Words.Culture, Words.MarginFormat, Revenue == 0 ? 0 : 100 * Profit / Revenue);

    public string Delta =>
        Previous == 0 ? "—" : string.Format(Words.Culture, Words.ChangeFormat, (Revenue / Previous - 1) * 100);

    public bool IsDown => Revenue < Previous;
    public string Volume => Words.Pcs(Units);
}

namespace AppShell.Avalonia.Inventory.ViewModels.Reports;

public sealed class DayAmount
{
    private const string CaptionFormat = "{0}  ·  {1}";

    public DayAmount(DateOnly date, decimal amount, decimal previous)
    {
        Date = date;
        Amount = amount;
        Previous = previous;
    }

    public DateOnly Date { get; }
    public decimal Amount { get; }
    public decimal Previous { get; }
    public string Label => Words.Date(Date);
    public string Caption => string.Format(CaptionFormat, Label, Words.Money(Amount));
}

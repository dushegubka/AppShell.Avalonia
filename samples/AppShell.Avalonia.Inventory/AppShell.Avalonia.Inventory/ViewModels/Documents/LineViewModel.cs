namespace AppShell.Avalonia.Inventory.ViewModels.Documents;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Domain;

public sealed partial class LineViewModel : ObservableObject
{
    private readonly DraftViewModel _draft;

    public LineViewModel(DraftViewModel draft, StockRow row)
    {
        _draft = draft;
        Row = row;
        Quantity = (draft.Kind == Operation.Count ? row.Stock.OnHand : 1).ToString();
        Price = Words.Number(draft.Kind is Operation.Reserve or Operation.Sale ? row.Item.Price : row.Item.Cost);
    }

    public StockRow Row { get; }

    public bool CanPrice =>
        _draft.Kind is Operation.Sale or Operation.Reserve or Operation.Receipt or Operation.Purchase;

    public string StockHint => string.Format(Words.FreeFormat, Row.Stock.Available);

    [ObservableProperty] public partial string Quantity { get; set; }
    [ObservableProperty] public partial string Price { get; set; }

    public decimal Subtotal => (Words.ReadPrice(Price ?? string.Empty) ?? 0) * (Units ?? 0);
    public string Value => Words.Money(Subtotal);
    private int Maximum => _draft.IsCount ? int.MaxValue : StockBook.Limit;

    public int? Units => int.TryParse(Quantity, out var units) &&
                         units >= (_draft.Kind == Operation.Count ? 0 : 1) && units <= Maximum
        ? units
        : null;

    public bool Valid => Units is not null && Words.ReadPrice(Price ?? string.Empty) is not null;

    partial void OnPriceChanged(string value) => Changed();
    partial void OnQuantityChanged(string value) => Changed();

    private void Changed()
    {
        OnPropertyChanged(nameof(Value));
        OnPropertyChanged(nameof(Valid));
        _draft.Recalculate();
    }

    [RelayCommand]
    private void Increase() => Quantity = Math.Min(Maximum, (long)(Units ?? 0) + 1).ToString();

    [RelayCommand]
    private void Decrease() => Quantity = Math.Max(_draft.Kind == Operation.Count ? 0 : 1, (Units ?? 1) - 1).ToString();

    [RelayCommand]
    private void Remove() => _draft.RemoveCommand.Execute(this);
}

namespace AppShell.Avalonia.Inventory.ViewModels.Documents;

using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Domain;

public sealed partial class DraftViewModel : ObservableObject
{
    private const string AllProducts = "Заполнить по остаткам";
    private const string MissingProducts = "Добавить дефицит";
    private const string NothingToFill = "Недостающие позиции уже в заказе или в пути.";
    private readonly StockBook _book;

    public DraftViewModel(Operation kind, Warehouse location, StockBook book)
    {
        Kind = kind;
        Location = location;
        _book = book;
        Destinations = Enum.GetValues<Warehouse>().Where(w => w != location)
            .Select(w => new Choice<Warehouse>(w, w.Label())).ToArray();
        Destination = Destinations[0];
    }

    public Warehouse Location { get; }
    public Operation Kind { get; }
    public string LocationName => Location.Label();
    public string Title => Kind.Label();
    public bool CanFill => Kind is Operation.Count or Operation.Purchase;
    public string FillLabel => IsCount ? AllProducts : MissingProducts;
    public bool IsTransfer => Kind == Operation.Transfer;
    public bool IsCount => Kind == Operation.Count;
    public bool IsOrder => Kind is Operation.Purchase or Operation.Reserve;
    public bool HasLines => Lines.Count != 0;
    public bool Dirty => HasLines || !string.IsNullOrWhiteSpace(Note) || !string.IsNullOrWhiteSpace(Party);

    public string PartyLabel => Kind switch
    {
        Operation.Purchase or Operation.Receipt => Words.SupplierLabel,
        Operation.Sale or Operation.Reserve => Words.ClientLabel,
        _ => Words.ReasonLabel
    };

    public string Action => Kind switch
    {
        Operation.Purchase => "Создать заказ",
        Operation.Reserve => "Зарезервировать",
        Operation.Receipt => "Принять товары",
        Operation.Sale => "Провести продажу",
        Operation.WriteOff => "Списать",
        Operation.Transfer => "Переместить",
        _ => "Применить пересчёт"
    };

    public Choice<Warehouse>[] Destinations { get; }
    public ObservableCollection<LineViewModel> Lines { get; } = [];

    [ObservableProperty] public partial Choice<Warehouse> Destination { get; set; }
    [ObservableProperty] public partial string Party { get; set; } = string.Empty;
    [ObservableProperty] public partial string Note { get; set; } = string.Empty;
    [ObservableProperty] public partial string Error { get; set; } = string.Empty;

    public bool HasError => !string.IsNullOrEmpty(Error);
    public decimal Total => Lines.Sum(l => l.Subtotal);
    public string TotalText => Words.Money(Total);
    public string Volume => string.Format(Words.TotalFormat, Lines.Count, Lines.Sum(l => (long)(l.Units ?? 0)));

    [RelayCommand]
    private void Add(Product product)
    {
        var existing = Lines.FirstOrDefault(l => l.Row.Item.Id == product.Id);
        if (existing is not null)
        {
            if (!IsCount)
            {
                existing.IncreaseCommand.Execute(null);
            }

            return;
        }

        Lines.Add(new LineViewModel(this, new StockRow(product, Location, _book.At(Location, product.Id))));
        Recalculate();
    }

    [RelayCommand]
    private void Fill()
    {
        if (!CanFill)
        {
            return;
        }

        var originalCount = Lines.Count;
        var included = Lines.Select(line => line.Row.Item.Id).ToHashSet();
        foreach (var product in _book.Data.Products)
        {
            if (included.Contains(product.Id))
            {
                continue;
            }

            var stock = _book.At(Location, product.Id);
            var units = IsCount ? stock.OnHand : product.Minimum - stock.Available - stock.Expected;
            if (IsCount || units > 0)
            {
                Lines.Add(new LineViewModel(this, new StockRow(product, Location, stock))
                {
                    Quantity = units.ToString()
                });
            }
        }

        Recalculate();
        if (!IsCount && Lines.Count == originalCount)
        {
            Error = NothingToFill;
        }
    }

    [RelayCommand]
    private void Remove(LineViewModel line)
    {
        Lines.Remove(line);
        Recalculate();
    }

    internal void Recalculate()
    {
        Error = string.Empty;
        OnPropertyChanged(nameof(TotalText));
        OnPropertyChanged(nameof(Volume));
        OnPropertyChanged(nameof(HasLines));
    }

    partial void OnErrorChanged(string value) => OnPropertyChanged(nameof(HasError));

    public Document? Build()
    {
        if (!HasLines || Lines.Any(l => !l.Valid))
        {
            Error = HasLines ? Words.InvalidLine : Words.EmptyDraft;
            return null;
        }

        return new Document
        {
            Kind = Kind, Warehouse = Location, Destination = IsTransfer ? Destination.Value : null,
            Note = Note ?? string.Empty, Party = Party ?? string.Empty,
            Lines = Lines.Select(l => new StockLine
            {
                ProductId = l.Row.Item.Id, Quantity = l.Units.GetValueOrDefault(),
                Price = Words.ReadPrice(l.Price).GetValueOrDefault()
            }).ToArray()
        };
    }
}

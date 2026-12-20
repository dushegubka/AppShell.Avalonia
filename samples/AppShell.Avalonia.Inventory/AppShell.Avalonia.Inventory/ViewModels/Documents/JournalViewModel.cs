namespace AppShell.Avalonia.Inventory.ViewModels.Documents;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Domain;

public sealed partial class JournalViewModel : ObservableObject
{
    private const string AllTypes = "Все операции";
    private EntryRow[] _source = [];
    private StockBook? _book;

    public JournalViewModel(bool orders)
    {
        Orders = orders;
        OnlyPending = orders;
        Types =
        [
            new(null, AllTypes), .. Enum.GetValues<Operation>()
                .Where(k => !orders || k is Operation.Reserve or Operation.Purchase)
                .Select(k => new Choice<Operation?>(k, k.Label()))
        ];
    }

    public bool Orders { get; }
    public Choice<Operation?>[] Types { get; }

    [ObservableProperty] public partial string Search { get; set; } = string.Empty;
    [ObservableProperty] public partial int KindIndex { get; set; }
    [ObservableProperty] public partial bool OnlyPending { get; set; }
    [ObservableProperty] public partial EntryRow[] Rows { get; private set; } = [];

    public void Refresh(StockBook book, EntryRow[] history)
    {
        _book = book;
        _source = Orders
            ? history.Where(r => r.Document.Kind is Operation.Reserve or Operation.Purchase).ToArray()
            : history;
        Filter();
    }

    [RelayCommand]
    private void Clear()
    {
        OnlyPending = false;
        KindIndex = 0;
        Search = string.Empty;
    }

    partial void OnKindIndexChanged(int value) => Filter();
    partial void OnOnlyPendingChanged(bool value) => Filter();
    partial void OnSearchChanged(string value) => Filter();

    private void Filter()
    {
        var query = Search?.Trim() ?? string.Empty;
        var kind = KindIndex > 0 ? Types[KindIndex].Value : null;
        Rows = _source.Where(row => (!OnlyPending || row.Pending) &&
                                    (kind is null || row.Document.Kind == kind) && Matches(row, query)).ToArray();
    }

    private bool Matches(EntryRow row, string query)
    {
        if (query.Length == 0 || Contains(row.Party) || Contains(row.Number) || Contains(row.Document.Note))
        {
            return true;
        }

        return row.Document.Lines.Any(line =>
        {
            var item = _book!.ProductById(line.ProductId);
            return Contains(item.Name) || Contains(item.Sku);
        });

        bool Contains(string text) => text.Contains(query, StringComparison.OrdinalIgnoreCase);
    }
}

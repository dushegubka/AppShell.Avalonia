namespace AppShell.Avalonia.Inventory.ViewModels.Documents;

using CommunityToolkit.Mvvm.Input;
using Domain;
using global::AppShell.Avalonia.Overlays.Results;

public sealed partial class DocumentCardViewModel
{
    private readonly OverlayContext<EntryRow, bool> _context;
    private const string Receive = "Принять на склад";
    private const string Ship = "Отгрузить";
    private const string RelatedFormat = "Связанный документ № {0}";

    public DocumentCardViewModel(OverlayContext<EntryRow, bool> context, StockBook book)
    {
        _context = context;
        var doc = Row.Document;
        Lines = doc.Lines.Select(l => new DetailLine(book.ProductById(l.ProductId), l, doc.Kind)).ToArray();
        var related = doc.OriginId ?? book.Data.Documents.FirstOrDefault(d => d.OriginId == doc.Id)?.Id;
        Related = related is not null ? string.Format(RelatedFormat, related) : string.Empty;
    }

    public EntryRow Row => _context.Input;
    public DetailLine[] Lines { get; }
    public string Related { get; }
    public string Confirm => Row.Document.Kind == Operation.Purchase ? Receive : Ship;

    [RelayCommand]
    private void Fulfill() => _context.Complete(true);

    [RelayCommand]
    private void Reject() => _context.Complete(false);

    [RelayCommand]
    private void Cancel() => _context.Cancel();
}

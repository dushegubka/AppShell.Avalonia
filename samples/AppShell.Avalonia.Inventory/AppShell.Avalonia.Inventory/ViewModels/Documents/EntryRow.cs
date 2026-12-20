namespace AppShell.Avalonia.Inventory.ViewModels.Documents;

using Domain;

public sealed class EntryRow
{
    public EntryRow(Document document, Warehouse warehouse)
    {
        Document = document;
        Source = warehouse;
    }

    public Document Document { get; }
    public Warehouse Source { get; }
    public bool Pending => Document.State == DocumentState.Pending;
    public bool Cancelled => Document.State == DocumentState.Cancelled;

    public bool Incoming => Document.Kind == Operation.Receipt ||
                            Document.Kind == Operation.Transfer && Source == Document.Destination;

    public bool Outgoing => Document.Kind is Operation.Sale or Operation.WriteOff ||
                            Document.Kind == Operation.Transfer && Source == Document.Warehouse;

    public bool Neutral => !Pending && !Incoming && !Outgoing;
    public string Number => string.Format(Words.NumberFormat, Document.Id);
    public string Date => Words.Date(Document.Date);
    public string Title => Document.Kind.Label();

    public string Party => Document.Destination is { } destination
        ? string.Format(Words.TransferFormat, Document.Warehouse.Label(), destination.Label())
        : string.IsNullOrWhiteSpace(Document.Party)
            ? Document.Warehouse.Label()
            : Document.Party;

    public string Total => Words.Money(Document.Total);

    public string Status => Document.State switch
    {
        DocumentState.Posted => "Проведён",
        DocumentState.Cancelled => "Отменён",
        DocumentState.Fulfilled => "Исполнен",
        _ when Document.Kind == Operation.Purchase => "В пути",
        _ => "В резерве"
    };

    public string Volume =>
        string.Format(Words.TotalFormat, Document.Lines.Length, Document.Lines.Sum(l => (long)l.Quantity));
}

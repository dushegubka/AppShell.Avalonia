namespace AppShell.Avalonia.Inventory.Domain;

public sealed class Change
{
    private Change(StockBook? next, string? error, Guid revision)
    {
        BaseRevision = revision;
        Next = next;
        Error = error;
    }

    public Guid BaseRevision { get; }
    public StockBook? Next { get; }
    public string? Error { get; }

    internal static Change Reject(string message) => new(null, message, Guid.Empty);

    internal static Change Accept(StockData data) =>
        new(new StockBook(data with { Revision = Guid.NewGuid() }), null, data.Revision);
}

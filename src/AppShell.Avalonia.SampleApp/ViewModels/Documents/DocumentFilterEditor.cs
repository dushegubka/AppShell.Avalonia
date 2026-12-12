namespace AppShell.Avalonia.SampleApp.ViewModels.Documents;

using global::AppShell.Avalonia.Overlays.Results;

public sealed class DocumentFilterEditor
{
    private readonly OverlayContext<DocumentFilters, DocumentFilters> _context;

    public DocumentFilterEditor(OverlayContext<DocumentFilters, DocumentFilters> context)
    {
        _context = context;
        Query = context.Input.Query;
        ActiveOnly = context.Input.ActiveOnly;
    }

    public string? Query { get; set; }
    public bool ActiveOnly { get; set; }

    public void Apply() => _context.Complete(new DocumentFilters(Query ?? string.Empty, ActiveOnly));
}

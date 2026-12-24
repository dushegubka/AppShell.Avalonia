namespace AppShell.Avalonia.SampleApp.ViewModels.Documents;

using global::AppShell.Avalonia.Overlays.Results;

public sealed class DocumentFilterViewModel
{
    private readonly OverlayContext<DocumentFilters, DocumentFilters> _context;

    public DocumentFilterViewModel(OverlayContext<DocumentFilters, DocumentFilters> context)
    {
        _context = context;
        Query = context.Input.Query;
        ActiveOnly = context.Input.ActiveOnly;
    }

    public string? Query { get; set; }
    public bool ActiveOnly { get; set; }

    public void Apply() => _context.Complete(new DocumentFilters(Query ?? string.Empty, ActiveOnly));
}

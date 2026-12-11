namespace AppShell.Avalonia.SampleApp.ViewModels;

using global::AppShell.Avalonia.Overlays;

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

public sealed record DocumentFilters(string Query, bool ActiveOnly);

internal sealed class DocumentFilterDemo
{
    private static readonly (string Name, bool Active)[] _documents =
    [
        ("Planning draft", true),
        ("Invoice", true),
        ("Archived report", false)
    ];

    private static readonly BottomSheetDetents _detents = new([0.6, 0.9]);
    private readonly IBottomSheetService _bottomSheets;
    private DocumentFilters _current = new(string.Empty, false);

    public DocumentFilterDemo(IBottomSheetService bottomSheets)
    {
        _bottomSheets = bottomSheets;
    }

    public IEnumerable<string> VisibleNames => _documents
        .Where(document => (!_current.ActiveOnly || document.Active) &&
            document.Name.Contains(_current.Query, StringComparison.OrdinalIgnoreCase))
        .Select(document => document.Name)
        .ToArray();

    public async Task EditAsync(bool resizable = false)
    {
        var result = await (resizable
            ? _bottomSheets.ShowAsync<DocumentFilters, DocumentFilters>(
                _current, static context => new DocumentFilterEditor(context), _detents)
            : _bottomSheets.ShowAsync<DocumentFilters, DocumentFilters>(
                _current, static context => new DocumentFilterEditor(context)));

        if (result is OverlayResult<DocumentFilters>.Completed applied)
        {
            _current = applied.Value;
        }
    }
}

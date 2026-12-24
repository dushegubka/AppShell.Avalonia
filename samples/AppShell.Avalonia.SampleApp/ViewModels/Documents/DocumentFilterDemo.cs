namespace AppShell.Avalonia.SampleApp.ViewModels.Documents;

using global::AppShell.Avalonia.Overlays.BottomSheets;
using global::AppShell.Avalonia.Overlays.Results;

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

    public IEnumerable<string> VisibleNames => MatchingNames(_current);

    internal static IEnumerable<string> MatchingNames(DocumentFilters filter) => _documents
        .Where(document => (!filter.ActiveOnly || document.Active) &&
                           document.Name.Contains(filter.Query, StringComparison.OrdinalIgnoreCase))
        .Select(document => document.Name)
        .ToArray();

    public async Task EditAsync(bool resizable = false)
    {
        var result = await (resizable
            ? _bottomSheets.ShowAsync<DocumentFilters, DocumentFilters>(
                _current, static context => new DocumentFilterViewModel(context), _detents)
            : _bottomSheets.ShowAsync<DocumentFilters, DocumentFilters>(
                _current, static context => new DocumentFilterViewModel(context)));

        if (result is OverlayResult<DocumentFilters>.Completed applied)
        {
            _current = applied.Value;
        }
    }
}

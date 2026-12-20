namespace AppShell.Avalonia.Inventory.Services;

using Domain;
using Storage;
using ViewModels;

public sealed class InventoryState
{
    private readonly StockFile _file;
    private readonly TimeProvider _clock;
    private StockBook? _book;
    private bool _saving;

    public InventoryState(StockFile file, TimeProvider clock)
    {
        _file = file;
        _clock = clock;
    }

    public event EventHandler? Changed;
    public DateOnly Today => DateOnly.FromDateTime(_clock.GetLocalNow().DateTime);
    public StockBook Book => _book ?? throw new InvalidOperationException();
    public Warehouse Location { get; set; }
    public bool Ready => _book is not null;
    public string Path => _file.FilePath;

    public async Task LoadAsync(CancellationToken token)
    {
        if (!_saving)
        {
            _book = await _file.LoadAsync(Today, token);
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    public Task<string?> ResetAsync(CancellationToken token) =>
        SaveAsync(Book.Data.Revision, DemoStock.Create(Today), token);

    public Task<string?> CommitAsync(Change candidate, CancellationToken token)
    {
        if (candidate.Next is null)
        {
            return Task.FromResult(candidate.Error);
        }

        return candidate.BaseRevision == Book.Data.Revision
            ? SaveAsync(candidate.BaseRevision, candidate.Next, token)
            : Task.FromResult<string?>(Words.NeedsRefresh);
    }

    private async Task<string?> SaveAsync(Guid expected, StockBook next, CancellationToken token)
    {
        if (_saving)
        {
            return Words.NeedsRefresh;
        }

        _saving = true;
        try
        {
            await _file.SaveAsync(expected, next, token);
            _book = next;
            Changed?.Invoke(this, EventArgs.Empty);
            return null;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            return Words.SaveError;
        }
        finally
        {
            _saving = false;
        }
    }
}

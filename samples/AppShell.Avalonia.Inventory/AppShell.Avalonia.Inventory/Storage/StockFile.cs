namespace AppShell.Avalonia.Inventory.Storage;

using System.Text.Json;
using Domain;

public sealed class StockFile
{
    private const string InvalidFile = "Файл склада повреждён. Исходные данные сохранены.";
    private const string OutOfDate = "Данные изменились в другом окне. Обновите журнал и повторите операцию.";
    private readonly string _folder;

    public StockFile(string folder)
    {
        _folder = folder;
        FilePath = Path.Combine(folder, "inventory.json");
    }

    public string FilePath { get; }

    public async Task<StockBook> LoadAsync(DateOnly day, CancellationToken token)
    {
        await Task.CompletedTask.ConfigureAwait(ConfigureAwaitOptions.ForceYielding);
        token.ThrowIfCancellationRequested();
        Directory.CreateDirectory(_folder);
        using var lease = Lock();
        if (File.Exists(FilePath))
        {
            return await ReadAsync(token).ConfigureAwait(false);
        }

        var book = DemoStock.Create(day);
        await WriteAsync(book, token).ConfigureAwait(false);
        return book;
    }

    public async Task SaveAsync(Guid expected, StockBook next, CancellationToken token)
    {
        await Task.CompletedTask.ConfigureAwait(ConfigureAwaitOptions.ForceYielding);
        token.ThrowIfCancellationRequested();
        using var lease = Lock();
        var stored = await ReadAsync(token).ConfigureAwait(false);
        if (stored.Data.Revision != expected)
        {
            throw new IOException(OutOfDate);
        }

        await WriteAsync(next, token).ConfigureAwait(false);
    }

    private FileStream Lock() => new(FilePath + ".lock", FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);

    private async Task<StockBook> ReadAsync(CancellationToken token)
    {
        try
        {
            await using var stream = File.OpenRead(FilePath);
            var data = await JsonSerializer.DeserializeAsync(stream, StockJson.Default.StockData, token)
                .ConfigureAwait(false);
            return new StockBook(data ?? throw new InvalidDataException(InvalidFile));
        }
        catch (Exception error) when (error is JsonException or OverflowException)
        {
            throw new InvalidDataException(InvalidFile, error);
        }
    }

    private async Task WriteAsync(StockBook book, CancellationToken token)
    {
        var temporary = FilePath + ".tmp";
        try
        {
            await using (var stream = new FileStream(temporary, FileMode.Create, FileAccess.Write, FileShare.None,
                             16384, FileOptions.Asynchronous | FileOptions.WriteThrough))
            {
                await JsonSerializer.SerializeAsync(stream, book.Data, StockJson.Default.StockData, token)
                    .ConfigureAwait(false);
                await stream.FlushAsync(token).ConfigureAwait(false);
            }

            token.ThrowIfCancellationRequested();
            File.Move(temporary, FilePath, overwrite: true);
        }
        finally
        {
            File.Delete(temporary);
        }
    }
}

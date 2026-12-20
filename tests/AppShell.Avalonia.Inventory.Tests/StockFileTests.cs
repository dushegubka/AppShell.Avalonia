namespace AppShell.Avalonia.Inventory.Tests;

using AwesomeAssertions;
using Domain;
using Storage;

public sealed class StockFileTests : IDisposable
{
    private static readonly DateOnly _day = new(2026, 8, 1);
    private static readonly TimeSpan _timeout = TimeSpan.FromSeconds(5);
    private readonly string _folder = Directory.CreateTempSubdirectory("InventoryTests-").FullName;

    [Fact]
    public async Task Reopen_RestoresDocumentsAndDoesNotReSeedOnDateChange()
    {
        // Arrange
        var file = new StockFile(_folder);
        var book = await file.LoadAsync(_day, TestContext.Current.CancellationToken)
            .WaitAsync(_timeout, TestContext.Current.CancellationToken);
        var saved = book.SaveProduct(book.Data.Products.First() with { Price = 121.43m }).Next!;

        // Act
        await file.SaveAsync(book.Data.Revision, saved, TestContext.Current.CancellationToken)
            .WaitAsync(_timeout, TestContext.Current.CancellationToken);
        var restored = await new StockFile(_folder).LoadAsync(_day.AddDays(1), TestContext.Current.CancellationToken)
            .WaitAsync(_timeout, TestContext.Current.CancellationToken);

        // Assert
        restored.Data.Should().BeEquivalentTo(saved.Data);
        restored.Data.Products.First().Price.Should().Be(121.43m);
        foreach (var warehouse in Enum.GetValues<Warehouse>())
        {
            foreach (var product in restored.Data.Products)
            {
                restored.At(warehouse, product.Id).Available.Should().BeGreaterThanOrEqualTo(0);
            }
        }
    }

    [Fact]
    public async Task StaleWriter_CannotOverwriteANewerVersion()
    {
        // Arrange
        var file = new StockFile(_folder);
        var initial = await file.LoadAsync(_day, TestContext.Current.CancellationToken)
            .WaitAsync(_timeout, TestContext.Current.CancellationToken);
        var next = DemoStock.Create(_day.AddDays(1));
        await file.SaveAsync(initial.Data.Revision, next, TestContext.Current.CancellationToken)
            .WaitAsync(_timeout, TestContext.Current.CancellationToken);

        // Act
        var overwrite = () =>
            file.SaveAsync(initial.Data.Revision, initial, TestContext.Current.CancellationToken)
                .WaitAsync(_timeout, TestContext.Current.CancellationToken);

        // Assert
        await overwrite.Should().ThrowAsync<IOException>();
        var loaded = await file.LoadAsync(_day, TestContext.Current.CancellationToken)
            .WaitAsync(_timeout, TestContext.Current.CancellationToken);
        loaded.Data.Revision.Should().Be(next.Data.Revision);
    }

    [Fact]
    public async Task CorruptFile_IsReportedWithoutReplacingUserData()
    {
        // Arrange
        var file = new StockFile(_folder);
        await File.WriteAllTextAsync(file.FilePath, "[broken", TestContext.Current.CancellationToken)
            .WaitAsync(_timeout, TestContext.Current.CancellationToken);

        // Act
        var load = async () => await file.LoadAsync(_day, TestContext.Current.CancellationToken)
            .WaitAsync(_timeout, TestContext.Current.CancellationToken);

        // Assert
        await load.Should().ThrowAsync<InvalidDataException>();
        (await File.ReadAllTextAsync(file.FilePath, TestContext.Current.CancellationToken)
            .WaitAsync(_timeout, TestContext.Current.CancellationToken)).Should().Be("[broken");
    }

    [Fact]
    public async Task Commit_SecondChangeBasedOnOldBook_LeavesNewPriceOnDisk()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;
        var file = new StockFile(_folder);
        var state = new Services.InventoryState(file, TimeProvider.System);
        await state.LoadAsync(token).WaitAsync(_timeout, token);
        var item = state.Book.Data.Products[0];
        var first = state.Book.SaveProduct(item with { Price = 805m });
        var outdated = state.Book.SaveProduct(item with { Price = 12m });

        // Act
        await state.CommitAsync(first, token).WaitAsync(_timeout, token);
        var error = await state.CommitAsync(outdated, token).WaitAsync(_timeout, token);

        // Assert
        error.Should().NotBeNullOrEmpty();
        var reopened = await file.LoadAsync(_day, token).WaitAsync(_timeout, token);
        reopened.ProductById(item.Id).Price.Should().Be(805m);
        state.Book.ProductById(item.Id).Price.Should().Be(805m);
    }

    [Fact]
    public void Demo_ContainsTwoFullReportingPeriods()
    {
        // Arrange
        var today = _day;

        // Act
        var book = DemoStock.Create(today);

        // Assert
        foreach (var site in Enum.GetValues<Warehouse>())
        {
            book.Data.Documents.Where(d => d.Kind == Operation.Sale && d.Warehouse == site)
                .Select(d => d.Date).Distinct().Count().Should().BeGreaterThanOrEqualTo(60);
        }
    }

    [Fact]
    public async Task MissingJournal_IsNotAcceptedAsEmptyInventory()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;
        var file = new StockFile(_folder);
        await file.LoadAsync(_day, token).WaitAsync(_timeout, token);
        var json = await File.ReadAllTextAsync(file.FilePath, token);
        var truncated = json[..json.IndexOf(",\"Documents\"", StringComparison.Ordinal)] + "}";
        await File.WriteAllTextAsync(file.FilePath, truncated, token);

        // Act
        var load = async () => await file.LoadAsync(_day, token).WaitAsync(_timeout, token);

        // Assert
        await load.Should().ThrowAsync<InvalidDataException>();
    }

    public void Dispose() => Directory.Delete(_folder, recursive: true);
}

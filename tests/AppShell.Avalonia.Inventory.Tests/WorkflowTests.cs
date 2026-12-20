namespace AppShell.Avalonia.Inventory.Tests;

using AwesomeAssertions;
using Domain;
using Storage;
using ViewModels;
using ViewModels.Documents;
using ViewModels.Reports;

public sealed class WorkflowTests
{
    private static readonly DateOnly _day = new(2026, 8, 1);

    [Fact]
    public void Sale_ReportCountsPostedRevenueAndHistoricalCostOnlyForSelectedWarehouse()
    {
        // Arrange
        var book = DemoStock.Create(_day);
        var where = Warehouse.Shop;
        var before = new SalesReport(book, where, _day, 7);
        var item = book.Data.Products.Last();
        var sale = new Document
        {
            Warehouse = where, Kind = Operation.Sale,
            Lines = [new StockLine { ProductId = item.Id, Price = 30000m, Quantity = 2 }]
        };

        // Act
        var revised = book.Post(sale, _day).Next!.SaveProduct(item with { Cost = 1 }).Next!;
        var report = new SalesReport(revised, where, _day, 7);

        // Assert
        report.Revenue.Should().Be(before.Revenue + 60000m);
        report.Profit.Should().Be(before.Profit + 60000m - item.Cost * 2);
        report.Days.Should().HaveCount(7);
        report.Days.Sum(d => d.Amount).Should().Be(report.Revenue);
        report.Leaders.Sum(d => d.Amount).Should().Be(report.Revenue);
        new SalesReport(revised, Warehouse.Central, _day, 7).Revenue.Should()
            .Be(new SalesReport(book, Warehouse.Central, _day, 7).Revenue);
    }

    [Fact]
    public void Catalog_CombinesSearchAndStockFilter_AndResetsFilters()
    {
        // Arrange
        var vm = new CatalogViewModel();
        var book = DemoStock.Create(_day);
        vm.Refresh(book, Warehouse.Central);
        var total = vm.Rows.Length;

        // Act
        vm.Search = "samsung";
        vm.OnlyLow = true;

        // Assert
        vm.Rows.Should().ContainSingle();
        vm.Rows[0].Stock.Available.Should().Be(0);
        vm.ClearCommand.Execute(null);
        vm.Rows.Length.Should().Be(total);
    }

    [Fact]
    public void Restock_AccountsForExistingPurchasesAndReserves()
    {
        // Arrange
        var book = DemoStock.Create(_day);
        var draft = new DraftViewModel(Operation.Purchase, Warehouse.Central, book);

        // Act
        draft.FillCommand.Execute(null);
        draft.FillCommand.Execute(null);

        // Assert
        draft.Lines.Should().HaveCount(4);
        draft.Lines.Should().NotContain(l => l.Row.Item.Id == 3);
        foreach (var line in draft.Lines)
        {
            line.Units.Should().Be(line.Row.Item.Minimum - line.Row.Stock.Available - line.Row.Stock.Expected);
        }
    }

    [Fact]
    public void FullCount_KeepsEditedLinesAndFillsOthersWithPhysicalBalance()
    {
        // Arrange
        var book = DemoStock.Create(_day);
        var count = new DraftViewModel(Operation.Count, Warehouse.Shop, book);
        count.AddCommand.Execute(book.Data.Products.First());
        count.Lines.First().Quantity = "11";

        // Act
        count.FillCommand.Execute(null);

        // Assert
        count.Lines.Should().HaveCount(book.Data.Products.Length);
        count.Lines.First().Units.Should().Be(11);
        count.Lines.Skip(1).Should().OnlyContain(line => line.Units == line.Row.Stock.OnHand);
    }

    [Fact]
    public void Draft_MergesAddedProductsAndRecalculatesAfterEditOrDeletion()
    {
        // Arrange
        var book = DemoStock.Create(_day);
        var draft = new DraftViewModel(Operation.Sale, Warehouse.Shop, book);
        var item = book.Data.Products.Last();

        // Act
        draft.AddCommand.Execute(item);
        draft.AddCommand.Execute(item);
        var line = draft.Lines.Single();
        var starting = draft.Total;
        line.Quantity = "3";
        line.Price = "81,75";

        // Assert
        starting.Should().Be(item.Price * 2);
        draft.Total.Should().Be(245.25m);
        draft.Build()!.Lines.Single().Price.Should().Be(81.75m);
        line.Quantity = "-3";
        draft.Build().Should().BeNull();
        draft.RemoveCommand.Execute(line);
        draft.Total.Should().Be(0);
        draft.Build().Should().BeNull();
    }
}

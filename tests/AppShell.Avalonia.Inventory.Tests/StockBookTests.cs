namespace AppShell.Avalonia.Inventory.Tests;

using AwesomeAssertions;
using Domain;

public sealed class StockBookTests
{
    private static readonly DateOnly _day = new(2026, 8, 1);

    [Fact]
    public void Transfer_OneLineExceedsAvailable_ChangesNeitherWarehouse()
    {
        // Arrange
        var book = Start().Post(Draft(Operation.Reserve, 6), _day).Next!;
        var draft = Draft(Operation.Transfer, 5) with
        {
            Destination = Warehouse.Shop,
            Lines = [Line(2, 1), Line(1, 5)]
        };

        // Act
        var result = book.Post(draft, _day);

        // Assert
        result.Error.Should().NotBeNullOrEmpty();
        result.Next.Should().BeNull();
        book.At(Warehouse.Central, 1).Available.Should().Be(4);
        book.At(Warehouse.Central, 2).OnHand.Should().Be(3);
        book.At(Warehouse.Shop, 2).OnHand.Should().Be(0);
    }

    [Fact]
    public void Transfer_ExactlyFreeStock_PreservesTotalQuantity()
    {
        // Arrange
        var original = Start().Post(Draft(Operation.Reserve, 6), _day).Next!;

        // Act
        var book = original.Post(Draft(Operation.Transfer, 4) with { Destination = Warehouse.Shop }, _day).Next!;

        // Assert
        book.At(Warehouse.Central, 1).Available.Should().Be(0);
        book.At(Warehouse.Central, 1).OnHand.Should().Be(6);
        book.At(Warehouse.Shop, 1).Available.Should().Be(4);
        original.At(Warehouse.Central, 1).OnHand.Should().Be(10);
    }

    [Fact]
    public void Fulfill_ReservedOrder_ShipsExactlyOnceAndKeepsAgreedPrice()
    {
        // Arrange
        var reserved = Start().Post(Draft(Operation.Reserve, 8), _day).Next!;
        var order = reserved.Data.Documents.Last();

        // Act
        var shipped = reserved.Resolve(order.Id, true, _day).Next!;

        // Assert
        reserved.Post(Draft(Operation.Sale, 3), _day).Next.Should().BeNull();
        shipped.At(Warehouse.Central, 1).OnHand.Should().Be(2);
        shipped.At(Warehouse.Central, 1).Reserved.Should().Be(0);
        shipped.Data.Documents.Last().Kind.Should().Be(Operation.Sale);
        shipped.Data.Documents.Last().OriginId.Should().Be(order.Id);
        shipped.Data.Documents.Last().Total.Should().Be(800);
        shipped.Resolve(order.Id, true, _day).Next.Should().BeNull();
        shipped.Resolve(order.Id, false, _day).Next.Should().BeNull();
    }

    [Theory]
    [InlineData(Operation.Reserve)]
    [InlineData(Operation.Purchase)]
    public void Cancel_OpenOrder_ReleasesCommitmentWithoutMovement(Operation kind)
    {
        // Arrange
        var pending = Start().Post(Draft(kind, 4), _day).Next!;

        // Act
        var cancelled = pending.Resolve(pending.Data.Documents.Last().Id, false, _day).Next!;

        // Assert
        cancelled.At(Warehouse.Central, 1).OnHand.Should().Be(10);
        cancelled.At(Warehouse.Central, 1).Reserved.Should().Be(0);
        cancelled.At(Warehouse.Central, 1).Expected.Should().Be(0);
        cancelled.Data.Documents.Last().State.Should().Be(DocumentState.Cancelled);
    }

    [Fact]
    public void Purchase_IsNotAvailableUntilReceipt()
    {
        // Arrange
        var pending = Start().Post(Draft(Operation.Purchase, 12), _day).Next!;

        // Act
        var received = pending.Resolve(pending.Data.Documents.Last().Id, true, _day).Next!;

        // Assert
        pending.At(Warehouse.Central, 1).Available.Should().Be(10);
        pending.At(Warehouse.Central, 1).Expected.Should().Be(12);
        received.At(Warehouse.Central, 1).Available.Should().Be(22);
        received.At(Warehouse.Central, 1).Expected.Should().Be(0);
        received.Data.Documents.Last().Kind.Should().Be(Operation.Receipt);
    }

    [Fact]
    public void Count_RecordsDifferenceAndProtectsReservedStock()
    {
        // Arrange
        var book = Start().Post(Draft(Operation.Reserve, 3), _day).Next!;

        // Act
        var counted = book.Post(Draft(Operation.Count, 5), _day).Next!;

        // Assert
        counted.At(Warehouse.Central, 1).OnHand.Should().Be(5);
        counted.Data.Documents.Last().Lines.Single().Delta.Should().Be(-5);
        counted.Post(Draft(Operation.Count, 2), _day).Next.Should().BeNull();
        counted.Post(Draft(Operation.WriteOff, 3), _day).Next.Should().BeNull();
        Start().Post(Draft(Operation.Count, 0), _day).Next!.At(Warehouse.Central, 1).OnHand.Should().Be(0);
    }

    [Fact]
    public void InvalidDocument_RejectsAmbiguousLinesAndUnknownProducts()
    {
        // Arrange
        var book = Start();
        var sale = Draft(Operation.Sale, 4);

        // Act
        var invalid = new[]
        {
            sale with { Lines = [] }, sale with { Lines = [Line(1, 6), Line(1, 6)] },
            sale with { Lines = [Line(95, 1)] }, Draft(Operation.Transfer, 1) with { Destination = Warehouse.Central },
            Draft(Operation.Sale, 0), Draft(Operation.Receipt, -1), Draft((Operation)999, 1)
        };

        // Assert
        foreach (var draft in invalid)
        {
            book.Post(draft, _day).Next.Should().BeNull();
        }

        book.At(Warehouse.Central, 1).OnHand.Should().Be(10);
    }

    [Fact]
    public void Product_NormalizesSkuAndRejectsDuplicate()
    {
        // Arrange
        var book = Start();
        var product = book.Data.Products[0] with { Id = 0, Sku = "  new-42 " };

        // Act
        var created = book.SaveProduct(product).Next!;

        // Assert
        created.Data.Products.Last().Sku.Should().Be("NEW-42");
        created.SaveProduct(product with { Sku = "New-42" }).Next.Should().BeNull();
        created.Data.Products.Last().Id.Should().NotBe(0);
    }

    [Fact]
    public void Reopen_FulfilledOrderWithoutMatchingReceipt_IsRejected()
    {
        // Arrange
        var pending = Start().Post(Draft(Operation.Purchase, 6), _day).Next!;
        var book = pending.Resolve(pending.Data.Documents.Last().Id, true, _day).Next!;
        var incomplete = book.Data with { Documents = book.Data.Documents[..^1] };

        // Act
        var restore = () => new StockBook(incomplete);

        // Assert
        restore.Should().Throw<InvalidDataException>();
    }

    [Fact]
    public void Count_MoreThanSixDigits_CanRecordTheActualBalanceAfterRepeatedReceipts()
    {
        // Arrange
        var book = Start().Post(Draft(Operation.Receipt, 500000), _day).Next!
            .Post(Draft(Operation.Receipt, 500000), _day).Next!;

        // Act
        var result = book.Post(Draft(Operation.Count, 1000005), _day);

        // Assert
        result.Next.Should().NotBeNull();
        result.Next!.At(Warehouse.Central, 1).OnHand.Should().Be(1000005);
    }

    [Fact]
    public void Count_WithoutRoomForTheWholePurchase_IsRejected()
    {
        // Arrange
        var pending = Start().Post(Draft(Operation.Purchase, 40), _day).Next!;

        // Act
        var count = pending.Post(Draft(Operation.Count, int.MaxValue - 10), _day);

        // Assert
        count.Next.Should().BeNull();
        pending.At(Warehouse.Central, 1).Expected.Should().Be(40);
    }

    [Fact]
    public void Reopen_DamagedReceiptLines_RejectsFileInsteadOfDereferencingMissingLine()
    {
        // Arrange
        var pending = Start().Post(Draft(Operation.Purchase, 6), _day).Next!;
        var book = pending.Resolve(pending.Data.Documents.Last().Id, true, _day).Next!;
        Array.Clear(book.Data.Documents[^1].Lines);

        // Act
        var restore = () => new StockBook(book.Data);

        // Assert
        restore.Should().Throw<InvalidDataException>();
    }

    private static StockBook Start()
    {
        var item = new Product { Id = 1, Name = "Mouse", Sku = "M1", Cost = 50, Price = 100 };
        var book = new StockBook(new StockData { Products = [item, item with { Id = 2, Sku = "M2" }] });
        return book.Post(Draft(Operation.Receipt, 10) with { Lines = [Line(1, 10), Line(2, 3)] }, _day).Next!;
    }

    private static Document Draft(Operation kind, int units) => new()
    {
        Kind = kind, Warehouse = Warehouse.Central, Party = "Shop", Lines = [Line(1, units)]
    };

    private static StockLine Line(int id, int units) => new() { ProductId = id, Quantity = units, Price = 100 };
}

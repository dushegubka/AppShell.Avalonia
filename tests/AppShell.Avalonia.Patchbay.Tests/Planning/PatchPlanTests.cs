namespace AppShell.Avalonia.Patchbay.Tests.Planning;

using AwesomeAssertions;
using global::AppShell.Avalonia.Patchbay.Planning;
using global::AppShell.Avalonia.Patchbay.Inventory;

public sealed class PatchPlanTests
{
    private static readonly PortId _a = new(0, 0, 1);
    private static readonly PortId _b = new(1, 0, 2);
    private static readonly PortId _c = new(1, 1, 3);

    [Fact]
    public void ParkingTwoEndsReservesEachSourceAndFinishingOneKeepsTheOther()
    {
        // Arrange
        var plan = new PatchPlan([]);
        plan.Start(_a, Jacket.Mint);
        plan.Start(_b, Jacket.Amber);

        // Act
        var occupied = plan.Finish(_a, _b);
        var duplicate = plan.Start(_a, Jacket.Blue);
        var linked = plan.Finish(_a, _c);

        // Assert
        occupied.Should().Be(Outcome.Reserved);
        duplicate.Should().Be(Outcome.Reserved);
        linked.Should().Be(Outcome.Accepted);
        plan.Drafts.Should().ContainSingle().Which.Source.Should().Be(_b);
        plan.Projected.Should().ContainSingle().Which.Jacket.Should().Be(Jacket.Mint);
        plan.Current.Should().BeEmpty();
        plan.Commit().Should().Be(Outcome.Unfinished);
    }

    [Fact]
    public void InvalidTargetsLeaveDraftAndOccupancyUntouched()
    {
        // Arrange
        var plan = new PatchPlan([new Fiber(12, _b, _c, Jacket.Blue)]);
        plan.Start(_a, Jacket.Mint);

        // Act
        var loop = plan.Finish(_a, _a);
        var busy = plan.Finish(_a, _b);
        var invalid = plan.Finish(_a, new PortId(8, 77, 80));

        // Assert
        loop.Should().Be(Outcome.Loop);
        busy.Should().Be(Outcome.Occupied);
        invalid.Should().Be(Outcome.Missing);
        plan.Drafts.Should().ContainSingle();
        plan.Steps.Should().BeEmpty();
        plan.Projected.Should().Equal(plan.Current);
    }

    [Fact]
    public void MovingAnEndReservesBothEndsAndUndoRestoresTheOriginalLine()
    {
        // Arrange
        var link = new Fiber(12, _a, _b, Jacket.Blue);
        var plan = new PatchPlan([link]);

        // Act
        plan.Start(_a, Jacket.Coral).Should().Be(Outcome.Occupied);
        plan.Move(_b).Should().Be(Outcome.Accepted);
        var removed = plan.Disconnect(_a);
        plan.Finish(_a, _c).Should().Be(Outcome.Accepted);
        var projected = plan.Projected.Single();
        plan.Undo();

        // Assert
        removed.Should().Be(Outcome.Reserved);
        projected.Should().Be(new Fiber(12, _a, _c, Jacket.Blue));
        plan.Projected.Should().Equal(link);
        plan.Steps.Should().BeEmpty();
    }

    [Fact]
    public void PlaybackIsNonDestructiveAndCommitOnlyAcceptsTheReviewedVersion()
    {
        // Arrange
        var plan = new PatchPlan([]);
        plan.Start(_a, Jacket.Violet);
        plan.Finish(_a, _b);
        var version = plan.Version;
        plan.Disconnect(_b);
        plan.Start(_c, Jacket.Blue);
        plan.Finish(_c, _a);

        // Act
        var first = plan.At(1);
        var second = plan.At(2);
        var stale = plan.Commit(version);

        // Assert
        first.Should().ContainSingle().Which.Contains(_b).Should().BeTrue();
        second.Should().BeEmpty();
        stale.Should().Be(Outcome.Changed);
        plan.Current.Should().BeEmpty();
        plan.Commit().Should().Be(Outcome.Accepted);
        plan.Current.Should().ContainSingle().Which.Contains(_c).Should().BeTrue();
        plan.Steps.Should().BeEmpty();
    }

    [Fact]
    public void UndoCannotPutAConnectionOnAPortHeldByAnotherDraft()
    {
        // Arrange
        var plan = new PatchPlan([new Fiber(13, _a, _b, Jacket.Mint)]);
        plan.Disconnect(_a);
        plan.Start(_b, Jacket.Amber);

        // Act
        var blocked = plan.Undo();
        plan.Cancel(_b);
        var restored = plan.Undo();

        // Assert
        blocked.Should().Be(Outcome.Reserved);
        restored.Should().Be(Outcome.Accepted);
        plan.Projected.Should().HaveCount(1);
        plan.Drafts.Should().BeEmpty();
    }

    [Fact]
    public void SeedUsesRealAndExclusivePortsOnBothFaces()
    {
        // Arrange
        var plan = InventoryMap.CreatePlan();

        // Act
        var ports = plan.Current.SelectMany(line => new[] { line.A, line.B }).ToArray();

        // Assert
        ports.Should().OnlyHaveUniqueItems();
        ports.Should().OnlyContain(port => port.IsValid);
        ports.Should().Contain(port => port.Rear);
        plan.Current.Count(line => !line.A.Rear && line.A.Rack == 0 && line.B.Rack == 1)
            .Should().BeGreaterThanOrEqualTo(6);
    }

    [Theory]
    [InlineData(" a-12 ", 0)]
    [InlineData("B07", 1)]
    [InlineData("A-", -1)]
    [InlineData("A-120", -1)]
    [InlineData("", -1)]
    public void OfflineTagMatchesOnlyTheWholeRackIdentifier(string input, int rack)
    {
        // Arrange
        var tag = input;

        // Act
        var found = InventoryMap.FindRack(tag);

        // Assert
        found.Should().Be(rack);
    }
}

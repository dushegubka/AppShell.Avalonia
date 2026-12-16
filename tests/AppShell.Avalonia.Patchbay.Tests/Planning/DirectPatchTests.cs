namespace AppShell.Avalonia.Patchbay.Tests.Planning;

using AwesomeAssertions;
using global::AppShell.Avalonia.Patchbay.Inventory;
using global::AppShell.Avalonia.Patchbay.Planning;
using global::AppShell.Avalonia.Patchbay.ViewModels.Planning;

public sealed class DirectPatchTests
{
    private static readonly PortId _a = new(0, 0, 1);
    private static readonly PortId _b = new(1, 0, 5);
    private static readonly PortId _c = new(0, 0, 3);

    [Fact]
    public void DragMakesOneStepAndMovingKeepsTheOriginalCable()
    {
        // Arrange
        var plan = new PatchPlan([]);
        using var board = new BoardViewModel(plan) { Color = Jacket.Coral };
        var changes = 0;
        plan.Changed += (_, _) => changes++;

        // Act
        var created = board.Drop(_a, _b, plan.Version);
        var original = plan.Projected.Single();
        var moved = board.Drop(_a, _c, plan.Version);

        // Assert
        created.Should().BeTrue();
        moved.Should().BeTrue();
        changes.Should().Be(2);
        plan.Steps.Count.Should().Be(2);
        plan.Drafts.Should().BeEmpty();
        plan.Projected.Should().Equal(new Fiber(original.Id, _b, _c, Jacket.Coral));
        board.Selected.Should().Be(_c);
    }

    [Fact]
    public void DropIntoAnOccupiedPortOrAfterAnotherWindowEditsIsAtomic()
    {
        // Arrange
        var original = new Fiber(42, _a, _b, Jacket.Blue);
        var plan = new PatchPlan([original]);
        using var board = new BoardViewModel(plan);
        var version = plan.Version;

        // Act
        var busy = board.Drop(_c, _a, version);
        plan.Start(new PortId(2, 0, 4), Jacket.Mint);
        var stale = board.Drop(_b, _c, version);

        // Assert
        busy.Should().BeFalse();
        stale.Should().BeFalse();
        plan.Drafts.Should().HaveCount(1);
        plan.Steps.Should().BeEmpty();
        plan.Projected.Should().Equal(original);
    }

    [Fact]
    public void AnUnfinishedTransferAndAPreviewBlockOtherMoves()
    {
        // Arrange
        var plan = new PatchPlan([]);
        using var board = new BoardViewModel(plan);
        board.Begin();
        board.Pick(_a);

        // Act
        var pending = board.Drop(_b, _c, plan.Version);
        board.Pick(_b);
        board.Jump(0);
        var preview = board.Drop(_b, _c, plan.Version);

        // Assert
        pending.Should().BeFalse();
        preview.Should().BeFalse();
        board.Steps.Should().HaveCount(1);
        board.Lines.Should().BeEmpty();
    }
}

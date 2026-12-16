namespace AppShell.Avalonia.Patchbay.Tests.Planning;

using AwesomeAssertions;
using global::AppShell.Avalonia.Patchbay.Inventory;
using global::AppShell.Avalonia.Patchbay.Planning;
using global::AppShell.Avalonia.Patchbay.ViewModels.Planning;

public sealed class PreviewTests
{
    [Fact]
    public void EarlierStepDoesNotPermitRemovingPendingWork()
    {
        // Arrange
        var plan = InventoryMap.CreatePlan();
        using var board = new BoardViewModel(plan);
        board.Disconnect();
        board.Begin();
        board.Pick(new PortId(0, 0, 1));
        board.Jump(0);
        var draft = board.Drafts.Single();

        // Act
        board.Discard(draft);

        // Assert
        board.Previewing.Should().BeTrue();
        plan.Drafts.Should().Contain(draft);
        plan.Start(draft.Source, Jacket.Amber).Should().Be(Outcome.Reserved);
    }
}

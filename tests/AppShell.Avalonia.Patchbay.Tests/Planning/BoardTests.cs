namespace AppShell.Avalonia.Patchbay.Tests.Planning;

using AwesomeAssertions;
using global::AppShell.Avalonia.Patchbay.Inventory;
using global::AppShell.Avalonia.Patchbay.Planning;
using global::AppShell.Avalonia.Patchbay.ViewModels.Planning;

public sealed class BoardTests
{
    [Fact]
    public void ParkingAndResumingChoosesTheCorrectColorAndKeepsTheOtherCable()
    {
        // Arrange
        var board = new BoardViewModel(new PatchPlan([]));
        var port = new PortId(0, 0, 1);
        var other = new PortId(2, 0, 2);
        var target = new PortId(1, 2, 5);

        // Act
        board.Begin();
        board.Pick(port);
        board.Park();
        board.Color = Jacket.Amber;
        board.Begin();
        board.Pick(other);
        board.Resume(board.Drafts[0]);
        board.Pick(target);

        // Assert
        board.Lines.Should().ContainSingle().Which.Jacket.Should().Be(Jacket.Mint);
        board.Drafts.Should().ContainSingle().Which.Source.Should().Be(other);
        board.Selected.Should().Be(target);
        board.Active.Should().BeNull();
    }

    [Fact]
    public void SelectingBusyPortKeepsNewConnectionActiveAndPreviewCannotChangePlan()
    {
        // Arrange
        var board = new BoardViewModel(InventoryMap.CreatePlan());
        var used = board.Lines[0].A;
        board.Begin();
        board.Pick(new PortId(0, 0, 1));

        // Act
        board.Pick(used);

        // Assert
        board.Active.Should().NotBeNull();
        board.Steps.Should().BeEmpty();

        // Act
        board.Pick(new PortId(1, 1, 8));
        board.Jump(0);
        board.Pick(used);
        board.Disconnect();

        // Assert
        board.Steps.Should().HaveCount(1);
        board.Lines.Should().Contain(line => line.A == used);
        board.Previewing.Should().BeTrue();
    }

    [Fact]
    public void MultipleWindowsShareThePlanButTrackSelectionAndStepIndependently()
    {
        // Arrange
        var plan = InventoryMap.CreatePlan();
        using var first = new BoardViewModel(plan);
        using var second = new BoardViewModel(plan);
        var original = second.Selected;
        var count = second.Lines.Count;

        // Act
        first.Pick(first.Lines[1].A);
        first.Disconnect();
        second.Jump(0);

        // Assert
        first.Lines.Count.Should().Be(count - 1);
        second.Steps.Should().HaveCount(1);
        second.Lines.Count.Should().Be(count);
        second.Selected.Should().Be(original);
        first.Selected.Should().NotBe(original);
    }
}

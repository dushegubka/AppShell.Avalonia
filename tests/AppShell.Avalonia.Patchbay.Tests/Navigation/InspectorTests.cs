namespace AppShell.Avalonia.Patchbay.Tests.Navigation;

using AwesomeAssertions;
using global::AppShell.Avalonia.Patchbay.Composition;
using global::AppShell.Avalonia.Patchbay.Inventory;
using global::Avalonia.Headless.XUnit;

public sealed class InspectorTests
{
    [AvaloniaFact]
    public async Task RemoteEndActionMovesToTheOppositeRackAndOffersTheReturnTrip()
    {
        // Arrange
        await using var desk = Workspace.Create();
        var model = desk.Model;
        model.Resize(390);
        var original = model.Board.Selected;

        // Act
        await model.Panel.TraceCommand.ExecuteAsync(null).WaitAsync(TimeSpan.FromSeconds(4));

        // Assert
        model.Active.Should().BeSameAs(model.Right);
        model.Board.Info.Peer.Should().Be(original);
        model.Board.Info.Measured.Should().BeFalse();
        model.Board.Info.Passive.Should().BeTrue();
        model.Board.Info.RemoteRack.Should().Be(original.RackName);
    }

    [AvaloniaFact]
    public async Task FlippingSameRackViewedFromBothEndsDoesNotDuplicateItsFace()
    {
        // Arrange
        await using var desk = Workspace.Create();
        var model = desk.Model;
        model.Board.Begin();
        model.Board.Pick(new PortId(0, 0, 1));
        model.Board.Pick(new PortId(0, 0, 1, true));
        await model.Panel.TraceCommand.ExecuteAsync(null).WaitAsync(TimeSpan.FromSeconds(4));

        // Act
        await model.Left.FlipCommand.ExecuteAsync(null).WaitAsync(TimeSpan.FromSeconds(4));

        // Assert
        model.Left.Rear.Should().NotBe(model.Right.Rear);
        model.Left.Rack.Should().BeSameAs(model.Right.Rack);
    }
}

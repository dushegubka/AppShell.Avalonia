namespace AppShell.Avalonia.Meridian.Tests.Scenarios;

using AwesomeAssertions;
using global::Avalonia.Headless.XUnit;
using global::AppShell.Avalonia.Meridian.Composition;
using global::AppShell.Avalonia.Meridian.ViewModels.Moves;

public sealed class NotificationTests
{
    [AvaloniaFact(Timeout = 15000)]
    public async Task Disconnect_DuringUndo_ConnectionWinsAndUndoResumes()
    {
        // Arrange
        await using var services = MeridianComposition.Create();
        await using var desk = new MeridianWindow(services);
        var pending = desk.Model.Demonstrate();
        var editor = await desk.VisibleAsync<MoveViewModel>();
        editor.Compare();
        editor.Apply();
        var first = await desk.VisibleAsync<UndoViewModel>();

        // Act
        var outage = desk.Model.ToggleLink();
        var connection = await desk.VisibleAsync<ConnectionViewModel>();
        var lost = !desk.Model.Board.Connected;
        connection.Restore();
        await outage;
        var restored = await desk.VisibleAsync<UndoViewModel>();
        restored.Undo();
        await pending;

        // Assert
        lost.Should().BeTrue();
        desk.Model.Board.Connected.Should().BeTrue();
        restored.Should().BeSameAs(first);
        desk.Model.Board.History.Last().Reverted.Should().BeFalse();
        desk.Model.Board.History.First().Reverted.Should().BeTrue();
    }
}

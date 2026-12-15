namespace AppShell.Avalonia.Meridian.Tests.Scenarios;

using AwesomeAssertions;
using global::Avalonia;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Headless;
using global::Avalonia.Input;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Meridian.Planning;
using global::Avalonia.Headless.XUnit;
using Microsoft.Extensions.DependencyInjection;
using global::AppShell.Avalonia.Meridian.Composition;
using global::AppShell.Avalonia.Meridian.ViewModels.Timeline;
using global::AppShell.Avalonia.Meridian.ViewModels.Moves;
using global::AppShell.Avalonia.Meridian.ViewModels;
using global::AppShell.Avalonia.Meridian.Traffic;

public sealed class TimelineTests
{
    [AvaloniaFact(Timeout = 15000)]
    public async Task Drop_FromA02IntoB03_OpensPreviewBeforeAnyWrite()
    {
        // Arrange
        await using var services = MeridianComposition.Create();
        await using var desk = new MeridianWindow(services);
        var model = desk.Model;
        var flight = model.Focus.Current;
        var source = model.Board.Snapshot;

        // Act
        var drop = model.Timeline.Drop(flight, 6 * TimelineViewModel.LaneHeight);
        var move = await desk.VisibleAsync<MoveViewModel>();
        move.Cancel();
        await drop;

        // Assert
        move.Target.Should().Be(Gate.B03);
        move.Plan.Conflicts.Should().HaveCount(3);
        model.Board.Snapshot.Should().BeSameAs(source);
    }

    [AvaloniaTheory(Timeout = 15000)]
    [InlineData(true)]
    [InlineData(false)]
    public async Task PointerDrag_OtherWindowChangesAnotherFlight_DropKeepsOriginalGesture(bool externalChange)
    {
        // Arrange
        await using var services = MeridianComposition.Create();
        await using var desk = new MeridianWindow(services);
        var board = desk.Model.Board;
        var thumb = desk.Window.GetVisualDescendants().OfType<Thumb>()
            .Single(item => item.DataContext is Block { Selected: true });
        var start = thumb.TranslatePoint(new Point(42, 12), desk.Window)!.Value;
        var end = new Point(start.X, start.Y + 6 * TimelineViewModel.LaneHeight);
        desk.Window.MouseMove(start);
        desk.Window.MouseDown(start, MouseButton.Left);
        if (externalChange)
        {
            var another = desk.Model.Apron.Stands.Single(item => item.Gate == Gate.A01).Flight!;
            board.Apply(board.Snapshot.Preview(another.Id, Gate.A05, Strategy.Relocate, another.Service))
                .Should().Be(Decision.Accepted);
            desk.Window.UpdateLayout();
        }

        // Act
        desk.Window.MouseMove(end);
        desk.Window.MouseUp(end, MouseButton.Left);
        var editor = await desk.VisibleAsync<MoveViewModel>();
        editor.Cancel();

        // Assert
        editor.Flight.Id.Should().Be(TrafficSeed.FeaturedId);
        editor.Target.Should().Be(Gate.B03);
    }

    [AvaloniaFact(Timeout = 15000)]
    public async Task ZoomAndPan_PreservesSelectionAndClipsIntervalsAtViewport()
    {
        // Arrange
        await using var services = MeridianComposition.Create();
        await using var scope = services.CreateAsyncScope();
        var desk = scope.ServiceProvider.GetRequiredService<WorkspaceViewModel>();
        var timeline = desk.Timeline;

        // Act
        timeline.Resize(980);
        timeline.ZoomIn();
        timeline.Later();
        timeline.Now();

        // Assert
        timeline.Blocks.Should().OnlyContain(item => item.X >= 0 && item.X + item.Width <= 980.1);
        timeline.Blocks.Single(item => item.Selected).Flight.Id.Should().Be(desk.Focus.Current.Id);
    }
}

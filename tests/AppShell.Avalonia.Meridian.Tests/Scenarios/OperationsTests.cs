namespace AppShell.Avalonia.Meridian.Tests.Scenarios;

using AwesomeAssertions;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Controls;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Meridian.Composition;
using global::AppShell.Avalonia.Meridian.Traffic;
using global::AppShell.Avalonia.Meridian.Planning;
using global::AppShell.Avalonia.Meridian.ViewModels.Moves;
using global::AppShell.Avalonia.Meridian.ViewModels.Inspector;
using global::AppShell.Avalonia.Overlays.Hosting;

public sealed class OperationsTests
{
    [AvaloniaFact(Timeout = 15000)]
    public async Task Selection_ChangesGateFlightAndTimeline_WithinOneWindowOnly()
    {
        // Arrange
        await using var services = MeridianComposition.Create();
        await using var first = new MeridianWindow(services);
        await using var second = new MeridianWindow(services);
        var selected = first.Model.Apron.Stands.Single(item => item.Gate == Gate.B03);

        // Act
        await first.Model.Focus.Select(selected.Flight!);

        // Assert
        first.Model.Apron.Stands.Single(item => item.Selected).Gate.Should().Be(Gate.B03);
        first.Model.Timeline.Blocks.Single(item => item.Selected).Flight.Id.Should().Be(selected.Flight!.Id);
        first.Model.Focus.Current.Id.Should().Be(selected.Flight.Id);
        second.Model.Focus.Current.Id.Should().Be(TrafficSeed.FeaturedId);
        second.Model.Board.Should().BeSameAs(first.Model.Board);
    }

    [AvaloniaFact(Timeout = 15000)]
    public async Task Selection_FromAnotherSection_ResetsOnlyTheInspectorOfTheOldFlight()
    {
        // Arrange
        await using var services = MeridianComposition.Create();
        await using var desk = new MeridianWindow(services);
        var home = desk.Navigation.Current.Section!.Value;
        var summary = await desk.VisibleAsync<SummaryViewModel>();
        await summary.Crew();
        await desk.VisibleAsync<CrewViewModel>();
        await desk.Model.OpenSchedule();

        // Act
        var flight = desk.Model.Apron.Stands.Single(item => item.Gate == Gate.B03).Flight!;
        await desk.Model.Focus.Select(flight);
        await desk.Navigation.SelectSectionAsync(home);

        // Assert
        var inspector = await desk.VisibleAsync<SummaryViewModel>();
        inspector.Focus.Current.Id.Should().Be(flight.Id);
    }

    [AvaloniaFact(Timeout = 15000)]
    public async Task Inspector_BackFromCrew_LeavesParentSelectionIntact()
    {
        // Arrange
        await using var services = MeridianComposition.Create();
        await using var desk = new MeridianWindow(services);
        var summary = await desk.VisibleAsync<SummaryViewModel>();
        await summary.Crew();
        await desk.VisibleAsync<CrewViewModel>();

        // Act
        await desk.Navigation.GoBackAsync();

        // Assert
        (await desk.VisibleAsync<SummaryViewModel>()).Should().BeSameAs(summary);
        desk.Model.Focus.Current.Id.Should().Be(TrafficSeed.FeaturedId);
    }

    [AvaloniaFact(Timeout = 15000)]
    public async Task Move_ChangeTeamThenCommitAndUndo_UpdatesBothWindowsAtomically()
    {
        // Arrange
        await using var services = MeridianComposition.Create();
        await using var desk = new MeridianWindow(services);
        await using var monitor = new MeridianWindow(services);
        var original = monitor.Model.Board.Snapshot;
        var operation = desk.Model.Focus.Move(Gate.B03);
        var editor = await desk.VisibleAsync<MoveViewModel>();
        var change = editor.EditHandling();
        var handling = await desk.VisibleAsync<HandlingViewModel>();
        handling.Pick(Team.South);
        handling.Save();
        await change;
        editor.Compare();

        // Act
        var previewState = monitor.Model.Board.Snapshot;
        editor.Apply();
        var undo = await desk.VisibleAsync<UndoViewModel>();
        var committed = monitor.Model.Focus.Current;
        undo.Undo();
        await operation;

        // Assert
        previewState.Should().BeSameAs(original);
        committed.Gate.Should().Be(Gate.B03);
        committed.Service.Team.Should().Be(Team.South);
        monitor.Model.Board.Snapshot.Flights.Should().Equal(original.Flights);
        monitor.Model.Board.History.Should().HaveCount(2);
    }

    [AvaloniaFact(Timeout = 15000)]
    public async Task Reload_OtherWindowChangesBuses_RetainsOnlyExplicitEdits()
    {
        // Arrange
        await using var services = MeridianComposition.Create();
        await using var desk = new MeridianWindow(services);
        var opening = desk.Model.Focus.Move(Gate.B03);
        var editor = await desk.VisibleAsync<MoveViewModel>();
        var choose = editor.EditHandling();
        var handling = await desk.VisibleAsync<HandlingViewModel>();
        handling.Pick(Team.South);
        handling.Save();
        await choose;
        var before = desk.Model.Focus.Current;
        var other = desk.Model.Board.Snapshot.Preview(before.Id, before.Gate, Strategy.Relocate,
            before.Service with { Buses = 3 });
        desk.Model.Board.Apply(other).Should().Be(Decision.Accepted);

        // Act
        editor.Compare();
        editor.Apply();
        editor.Reload();
        var revised = editor.Plan.Changes[0].After.Service;
        editor.Compare();
        editor.Apply();
        (await desk.VisibleAsync<UndoViewModel>()).Undo();
        await opening;

        // Assert
        revised.Buses.Should().Be(3);
        revised.Team.Should().Be(Team.South);
    }

    [AvaloniaFact(Timeout = 15000)]
    public async Task ConcurrentMoves_OfflineAndOutdatedPreviews_DoNotCloseOrOverwrite()
    {
        // Arrange
        await using var services = MeridianComposition.Create();
        await using var desk = new MeridianWindow(services);
        var opening = desk.Model.Focus.Move(Gate.B03);
        var editor = await desk.VisibleAsync<MoveViewModel>();
        editor.Compare();
        var other = desk.Model.Board.Snapshot.Preview(0, Gate.B05, Strategy.Relocate, desk.Model.Focus.Current.Service);

        // Act
        desk.Model.Board.ToggleLink();
        editor.Apply();
        var offline = editor.Issue;
        desk.Model.Board.ToggleLink();
        desk.Model.Board.Apply(other);
        editor.Apply();
        var stale = editor.Issue;
        editor.Cancel();
        await opening;

        // Assert
        offline.Should().Be(Decision.Offline);
        stale.Should().Be(Decision.Stale);
        desk.Model.Focus.Current.Gate.Should().Be(Gate.B05);
    }

    [AvaloniaFact(Timeout = 15000)]
    public async Task CompactBoard_TransferAsSheet_PreservesPreviewWhenExpanding()
    {
        // Arrange
        await using var services = MeridianComposition.Create();
        await using var desk = new MeridianWindow(services, 740, 800);
        var pending = desk.Model.Focus.Move(Gate.B03);
        var editor = await desk.VisibleAsync<MoveViewModel>();
        var host = desk.Window.GetVisualDescendants().OfType<AppShellOverlayHost>().Single();
        var sheet = host.BottomSheet;
        editor.Compare();

        // Act
        desk.Window.Width = 1380;
        global::Avalonia.Threading.Dispatcher.UIThread.RunJobs();
        var expanded = await desk.VisibleAsync<MoveViewModel>();
        var dialog = host.Dialog;
        expanded.Cancel();
        await pending;

        // Assert
        sheet.Should().NotBeNull();
        dialog.Should().NotBeNull();
        expanded.Should().BeSameAs(editor);
        expanded.Comparing.Should().BeTrue();
        desk.Model.Board.History.Should().BeEmpty();
    }

    [AvaloniaFact(Timeout = 15000)]
    public async Task Catalogue_SearchAndSort_VirtualizesTheFullSchedule()
    {
        // Arrange
        await using var services = MeridianComposition.Create();
        await using var desk = new MeridianWindow(services);
        await desk.Model.OpenFlights();
        desk.Window.UpdateLayout();
        var list = desk.Window.GetVisualDescendants().OfType<ListBox>().Single(item => item.Name == "AllFlights");
        var realized = list.GetRealizedContainers().Count();

        // Act
        var catalog = desk.Model.Catalog;
        catalog.Query = "стамбул";
        catalog.ByDeparture();

        // Assert
        realized.Should().BeInRange(1, 100);
        catalog.Rows.Should().NotBeEmpty().And.OnlyContain(f => f.City == "Стамбул");
        catalog.Rows.Select(item => item.End).Should().BeInAscendingOrder();
    }
}

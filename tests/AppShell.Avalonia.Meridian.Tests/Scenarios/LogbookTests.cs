namespace AppShell.Avalonia.Meridian.Tests.Scenarios;

using AwesomeAssertions;
using global::Avalonia.Headless.XUnit;
using global::AppShell.Avalonia.Meridian.Composition;
using global::AppShell.Avalonia.Meridian.Traffic;
using global::AppShell.Avalonia.Meridian.ViewModels.Flights;

public sealed class LogbookTests
{
    [AvaloniaFact(Timeout = 15000)]
    public async Task RadioEntry_OpenByLinkAndReply_RecordsTextOnlyOnSubmit()
    {
        // Arrange
        await using var services = MeridianComposition.Create();
        await using var desk = new MeridianWindow(services);
        await desk.Model.OpenActivity();
        await desk.Model.OpenEntry(TrafficSeed.FeaturedId);
        var dossier = await desk.VisibleAsync<DossierViewModel>();
        var original = desk.Model.Board.Messages.Count;

        // Act
        var operation = dossier.Reply();
        var note = await desk.VisibleAsync<NoteViewModel>();
        note.Text = "Резервная группа готова";
        var before = desk.Model.Board.Messages.Count;
        await note.Send();
        await operation;

        // Assert
        before.Should().Be(original);
        desk.Model.Board.Messages[0].Text.Should().Be("Резервная группа готова");
        desk.Model.Board.Messages[0].FlightId.Should().Be(dossier.Flight.Id);
    }

    [AvaloniaFact(Timeout = 15000)]
    public async Task ThemeAndWorkspace_OneWindowChangesSections_OtherRetainsItsInspector()
    {
        // Arrange
        await using var services = MeridianComposition.Create();
        await using var first = new MeridianWindow(services);
        await using var second = new MeridianWindow(services);
        var previous = first.Navigation.Current.Section;

        // Act
        await second.Model.OpenSchedule();
        await second.Model.OpenActivity();

        // Assert
        first.Navigation.Current.Section.Should().Be(previous);
        second.Navigation.Current.Section.Should().NotBe(previous);
        first.Model.Focus.Reader.Should().NotBeSameAs(second.Model.Focus.Reader);
    }
}

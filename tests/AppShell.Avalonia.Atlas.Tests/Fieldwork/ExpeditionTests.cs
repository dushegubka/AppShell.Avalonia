namespace AppShell.Avalonia.Atlas.Tests.Fieldwork;

using AwesomeAssertions;
using global::AppShell.Avalonia.Atlas.Fieldwork;

public sealed class ExpeditionTests
{
    private readonly Expedition _expedition = new();

    [Fact]
    public void Plan_ValidInput_AddsMissionToSiteAndActivityLog()
    {
        // Arrange
        var site = _expedition.Sites[1];
        var plan = new MissionPlan("  Новая проба  ", site, _expedition.Crew[1]);
        var count = _expedition.ActiveCount;

        // Act
        var mission = _expedition.Plan(plan);

        // Assert
        _expedition.ActiveCount.Should().Be(count + 1);
        _expedition.Missions[0].Plan.Should().Be(plan with { Title = plan.Title.Trim() });
        _expedition.Search(site.Title, MissionFilter.Active).Should().Contain(mission);
        _expedition.Log[0].MissionId.Should().Be(mission.Id);
    }

    [Fact]
    public void FileReport_CompletedMission_LeavesActiveListAndEntersArchive()
    {
        // Arrange
        var mission = _expedition.Missions.First(item => !item.IsComplete);

        // Act
        var filed = _expedition.FileReport(mission, "Лёд 54 см");

        // Assert
        _expedition.Search(null, MissionFilter.Active).Should().NotContain(item => item.Id == mission.Id);
        _expedition.Search(mission.Plan.Owner.Name.ToUpperInvariant(), MissionFilter.Completed)
            .Should().Contain(filed);
        _expedition.GetMission(mission.Id).Report.Should().Be("Лёд 54 см");
    }

    [Fact]
    public void UndoReport_AfterAnotherReport_CannotRollBackNewerWork()
    {
        // Arrange
        var mission = _expedition.Missions.First(item => !item.IsComplete);
        var previous = _expedition.FileReport(mission, "Первый замер");
        _expedition.UndoReport(previous).Should().BeTrue();
        var current = _expedition.FileReport(_expedition.GetMission(mission.Id), "Повторный замер");

        // Act
        var undone = _expedition.UndoReport(previous);

        // Assert
        undone.Should().BeFalse();
        _expedition.GetMission(mission.Id).Should().Be(current);
    }

    [Fact]
    public void MarkRead_SameMessageTwice_OnlyDecrementsUnreadOnce()
    {
        // Arrange
        var signal = _expedition.Signals.First(item => item.IsUnread);
        var before = _expedition.UnreadCount;

        // Act
        _expedition.MarkRead(signal);
        _expedition.MarkRead(signal);

        // Assert
        _expedition.UnreadCount.Should().Be(before - 1);
        _expedition.Signals.Should().Contain(item => item.Id == signal.Id && !item.IsUnread);
    }
}

namespace AppShell.Avalonia.Dispatch.Tests.Desk;

using AwesomeAssertions;
using global::AppShell.Avalonia.Dispatch.Operations;
using global::AppShell.Avalonia.Dispatch.ViewModels.Desk;

public sealed class ScheduleTests
{
    [Fact]
    public void ShowRun_OutsideFilterAndVisibleTime_RevealsTheSelectedPath()
    {
        // Arrange
        var shift = new DispatchShift();
        using var schedule = new ScheduleViewModel(shift) { Filter = RunFilter.Delayed };
        schedule.ZoomInCommand.Execute(null);
        schedule.ZoomInCommand.Execute(null);

        // Act
        schedule.Select(745);

        // Assert
        schedule.Rows.Should().ContainSingle(row => row.Selected && row.Run.Number == 745);
        schedule.WindowStart.Should().BeLessThan(shift.Find(745).Arrival);
        (schedule.WindowStart + schedule.VisibleMinutes).Should().BeGreaterThan(shift.Find(745).Start);
    }

    [Fact]
    public void Filter_DelayedOnly_DoesNotAffectOtherWindowOrLoseSelection()
    {
        // Arrange
        var shift = new DispatchShift();
        using var left = new ScheduleViewModel(shift);
        using var right = new ScheduleViewModel(shift);

        // Act
        left.Select(751);
        left.Filter = RunFilter.Delayed;
        left.ZoomInCommand.Execute(null);

        // Assert
        left.Rows.Should().HaveCount(3).And.OnlyContain(row => row.Run.IsDelayed);
        left.VisibleMinutes.Should().BeLessThan(right.VisibleMinutes);
        right.Rows.Should().HaveCount(12);
        right.Selected.Number.Should().Be(742);
        left.Filter = RunFilter.All;
        left.Rows.Single(row => row.Selected).Run.Number.Should().Be(751);
    }

    [Fact]
    public void Selection_AfterApproval_ProjectsUpdatedObjectInBothWindows()
    {
        // Arrange
        var shift = new DispatchShift();
        using var left = new ScheduleViewModel(shift);
        using var right = new ScheduleViewModel(shift);
        shift.Submit(new Revision(left.Selected, 2, 1, shift.Crews[1], "Проверка"));

        // Act
        shift.Resolve(shift.Requests.First(), true);

        // Assert
        left.Selected.Delay.Should().Be(2);
        right.Selected.Should().BeSameAs(left.Selected);
        left.Rows.Single(row => row.Selected).Run.Should().BeSameAs(left.Selected);
    }

    [Fact]
    public void Search_ByTrainOrCrew_CanResetToFullList()
    {
        // Arrange
        var shift = new DispatchShift();
        using var board = new ScheduleViewModel(shift);

        // Act
        board.Search = " 742 ";

        // Assert
        board.Matches.Should().ContainSingle(run => run.Number == 742);
        board.Search = "мороз";
        board.Matches.Should().Contain(run => run.Number == 742);
        board.Search = "99999";
        board.Matches.Should().BeEmpty();
        board.Search = string.Empty;
        board.Matches.Should().HaveCount(shift.Runs.Count);
    }
}

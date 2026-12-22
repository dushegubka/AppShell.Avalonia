namespace AppShell.Avalonia.Dispatch.Tests.Operations;

using AwesomeAssertions;
using global::AppShell.Avalonia.Dispatch.Operations;

public sealed class DispatchShiftTests
{
    [Fact]
    public void Approve_ChangesScheduleAndCrewOnlyOnce()
    {
        // Arrange
        var shift = new DispatchShift();
        var run = shift.Find(742);
        var draft = new Revision(run, 4, 2, shift.Crews[2], "Смена пути");
        var before = shift.Log.Count;

        // Act
        shift.Submit(draft).Should().Be(Decision.Submitted);
        var ticket = shift.Requests.First();
        shift.Find(742).Should().BeSameAs(run);
        var accepted = shift.Resolve(ticket, true);
        var duplicate = shift.Resolve(ticket, true);

        // Assert
        accepted.Should().Be(Decision.Approved);
        duplicate.Should().Be(Decision.Expired);
        shift.Find(742).Arrival.Should().Be(run.Departure + run.Duration + 4);
        shift.Find(742).Track.Should().Be(2);
        shift.Find(742).Crew.Should().Be(shift.Crews[2]);
        shift.Log.Count.Should().Be(before + 2);
    }

    [Fact]
    public void Reject_DuplicateCannotOverwritePendingOrChangeRun()
    {
        // Arrange
        var shift = new DispatchShift();
        var run = shift.Find(742);
        var draft = new Revision(run, 0, 1, shift.Crews[1], "Проверка");
        shift.Submit(draft);
        var ticket = shift.Requests.First();

        // Act
        var duplicate = shift.Submit(draft);
        var decision = shift.Resolve(ticket, false);

        // Assert
        duplicate.Should().Be(Decision.Pending);
        decision.Should().Be(Decision.Rejected);
        shift.Find(742).Should().BeSameAs(run);
        shift.Submit(draft).Should().Be(Decision.Submitted);
    }

    [Fact]
    public void Reset_InvalidatesOtherWindowDraftAndRestoresDemo()
    {
        // Arrange
        var shift = new DispatchShift();
        var train = shift.Find(742);
        var draft = new Revision(train, 0, 3, shift.Crews[1], "Изменение");
        var start = shift.Now;
        var count = shift.Requests.Count;
        shift.Submit(draft);
        var old = shift.Requests.First();
        shift.Step(45);

        // Act
        shift.Reset();

        // Assert
        shift.Submit(draft).Should().Be(Decision.Expired);
        shift.Resolve(old, true).Should().Be(Decision.Expired);
        shift.Requests.Count.Should().Be(count);
        shift.Now.Should().Be(start);
        shift.Find(742).Delay.Should().Be(12);
    }

    [Theory]
    [InlineData(-1, 2)]
    [InlineData(61, 2)]
    [InlineData(5, 0)]
    [InlineData(5, 5)]
    public void Submit_InvalidParameters_LeavesQueueUnchanged(int delay, int track)
    {
        // Arrange
        var shift = new DispatchShift();
        var count = shift.Requests.Count;

        // Act
        var result = shift.Submit(new Revision(shift.Find(742), delay, track, shift.Crews[2], "Тест"));

        // Assert
        result.Should().Be(Decision.Invalid);
        shift.Requests.Count.Should().Be(count);
    }

    [Fact]
    public void Journey_BothDirections_KeepOrderedTimesAndCorrectTerminals()
    {
        // Arrange
        var shift = new DispatchShift();

        // Act
        var trips = shift.Runs.Select(run => run.Stops.ToArray()).ToArray();

        // Assert
        trips.Should().HaveSameCount(shift.Runs);
        trips.Should().OnlyContain(stops => stops.Length == 7);
        foreach (var run in shift.Runs)
        {
            run.Stops.Select(stop => stop.Minute).Should().BeInAscendingOrder();
            run.Stops[0].Station.Should().Be(run.Origin);
            run.Stops[^1].Station.Should().Be(run.Destination);
            run.Stops[^1].Minute.Should().Be(run.Arrival);
        }
    }
}

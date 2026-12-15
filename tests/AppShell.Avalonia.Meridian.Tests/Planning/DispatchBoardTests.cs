namespace AppShell.Avalonia.Meridian.Tests.Planning;

using AwesomeAssertions;
using global::AppShell.Avalonia.Meridian.Planning;
using global::AppShell.Avalonia.Meridian.Traffic;

public sealed class DispatchBoardTests
{
    private readonly DispatchBoard _board = new();

    [Fact]
    public void Preview_MainFlightAtB03_ShowsThreeConflictsWithoutMutatingSchedule()
    {
        // Arrange
        var before = _board.Snapshot;
        var flight = before.Get(TrafficSeed.FeaturedId);

        // Act
        var preview = before.Preview(flight.Id, Gate.B03, Strategy.Relocate, flight.Service);

        // Assert
        preview.Conflicts.Should().HaveCount(3);
        preview.Changes.Should().HaveCount(4);
        preview.Changes[0].After.Gate.Should().Be(Gate.B03);
        _board.Snapshot.Should().BeSameAs(before);
        _board.History.Should().BeEmpty();
    }

    [Theory]
    [InlineData(Strategy.Relocate)]
    [InlineData(Strategy.Delay)]
    [InlineData(Strategy.Alternate)]
    public void Apply_EveryStrategy_PreservesAllFlightsAndExclusiveGateUse(Strategy strategy)
    {
        // Arrange
        var snapshot = _board.Snapshot;
        var flight = snapshot.Get(TrafficSeed.FeaturedId);
        var plan = snapshot.Preview(flight.Id, Gate.B03, strategy, flight.Service);

        // Act
        var result = _board.Apply(plan);

        // Assert
        result.Should().Be(Decision.Accepted);
        _board.Snapshot.Flights.Should().HaveCountGreaterThan(2000);
        _board.Snapshot.Flights.Select(item => item.Id).Should().Equal(snapshot.Flights.Select(item => item.Id));
        foreach (var gate in _board.Snapshot.Flights.GroupBy(item => item.Gate))
        {
            var ordered = gate.OrderBy(item => item.Start).ToArray();
            ordered.Zip(ordered.Skip(1), (a, b) => a.End <= b.Start).Should().OnlyContain(free => free);
        }
    }

    [Fact]
    public void CommitAndUndo_ChangedServices_RestoresWholeTransaction()
    {
        // Arrange
        var before = _board.Snapshot;
        var flight = before.Get(TrafficSeed.FeaturedId);
        var service = new Handling(Team.South, 3, 10);
        var plan = before.Preview(flight.Id, Gate.B03, Strategy.Relocate, service);

        // Act
        _board.Apply(plan).Should().Be(Decision.Accepted);
        var moved = _board.Snapshot.Get(flight.Id);
        var undone = _board.Undo(plan);

        // Assert
        moved.Service.Should().Be(service);
        undone.Should().Be(Decision.Accepted);
        _board.Snapshot.Flights.Should().Equal(before.Flights);
        _board.History.Should().HaveCount(2);
        _board.Apply(plan).Should().Be(Decision.Stale);
    }

    [Fact]
    public void Apply_ConcurrentEditAndOldUndo_CannotClobberSecondWindow()
    {
        // Arrange
        var initial = _board.Snapshot;
        var flight = initial.Get(TrafficSeed.FeaturedId);
        var first = initial.Preview(flight.Id, Gate.B03, Strategy.Relocate, flight.Service);
        var stale = initial.Preview(flight.Id, Gate.B05, Strategy.Relocate, flight.Service);
        _board.Apply(first).Should().Be(Decision.Accepted);
        var next = _board.Snapshot.Preview(flight.Id, Gate.A01, Strategy.Alternate, flight.Service);
        _board.Apply(next).Should().Be(Decision.Accepted);
        var final = _board.Snapshot;

        // Act
        var rejected = _board.Apply(stale);
        var undo = _board.Undo(first);

        // Assert
        rejected.Should().Be(Decision.Stale);
        undo.Should().Be(Decision.Stale);
        _board.Snapshot.Should().BeSameAs(final);
    }

    [Fact]
    public void Apply_Offline_OnlyCommitsAfterReconnect()
    {
        // Arrange
        var flight = _board.Snapshot.Get(TrafficSeed.FeaturedId);
        var plan = _board.Snapshot.Preview(flight.Id, Gate.B03, Strategy.Delay, flight.Service);
        _board.ToggleLink();

        // Act
        var offline = _board.Apply(plan);
        _board.ToggleLink();
        var online = _board.Apply(plan);

        // Assert
        offline.Should().Be(Decision.Offline);
        online.Should().Be(Decision.Accepted);
        _board.History.Should().ContainSingle();
    }
}

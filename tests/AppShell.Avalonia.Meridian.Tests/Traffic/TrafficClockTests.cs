namespace AppShell.Avalonia.Meridian.Tests.Traffic;

using AwesomeAssertions;
using global::AppShell.Avalonia.Meridian.Traffic;
using global::AppShell.Avalonia.Meridian.Planning;

public sealed class TrafficClockTests
{
    [Fact]
    public void Tick_WhileOfflineOrPaused_RemainsFrozenAndNeverReplaysTheGap()
    {
        // Arrange
        var board = new DispatchBoard();
        var time = new TestClock();
        using var clock = new TrafficClock(board, time);
        var original = clock.Minute;

        // Act
        clock.Pause();
        time.Advance(TimeSpan.FromHours(2));
        clock.Pause();
        board.ToggleLink();
        time.Advance(TimeSpan.FromHours(1));
        board.ToggleLink();
        time.Advance(TimeSpan.FromMinutes(3));
        clock.Tick();

        // Assert
        clock.Minute.Should().Be(original + 3);
    }
}

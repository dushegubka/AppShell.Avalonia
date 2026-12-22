namespace AppShell.Avalonia.Dispatch.Tests.Desk;

using AwesomeAssertions;
using global::Avalonia;
using global::AppShell.Avalonia.Dispatch.Controls.Diagram;
using global::AppShell.Avalonia.Dispatch.Operations;

public sealed class DiagramScaleTests
{
    [Fact]
    public void Closest_NearIntersection_FavorsActualLineOverFirstWithinTolerance()
    {
        // Arrange
        var shift = new DispatchShift();
        var scale = new DiagramScale(new Size(940, 270), 812, 120);
        var train = shift.Find(6215);
        var point = scale.Along(train, 875);

        // Act
        var hit = scale.Closest(shift.Runs, point, 6);

        // Assert
        scale.Hits(shift.Find(742), point, 6).Should().BeTrue();
        hit.Should().BeSameAs(train);
    }

    [Theory]
    [InlineData(940, 370)]
    [InlineData(340, 245)]
    public void HitTest_ForwardAndReverseTrips_UseRenderedCoordinates(int width, int height)
    {
        // Arrange
        var shift = new DispatchShift();
        var scale = new DiagramScale(new Size(width, height), 810, 120);
        var outbound = shift.Find(742);
        var inbound = shift.Find(6215);

        // Act
        var point = scale.At(outbound, 3);
        var other = scale.At(inbound, 3);

        // Assert
        scale.Hits(outbound, point, 5).Should().BeTrue();
        scale.Hits(inbound, other, 5).Should().BeTrue();
        scale.Hits(outbound, new Point(2, 2), 5).Should().BeFalse();
        scale.At(inbound, 1).Y.Should().BeGreaterThan(scale.At(inbound, 5).Y);
        scale.At(outbound, 1).Y.Should().BeLessThan(scale.At(outbound, 5).Y);
        scale.MinuteAt(point.X).Should().Be(outbound.Stops[3].Minute);
        scale.X(930).Should().BeLessThanOrEqualTo(width);
    }
}

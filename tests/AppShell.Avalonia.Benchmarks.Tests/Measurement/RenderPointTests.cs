namespace AppShell.Avalonia.Benchmarks.Tests.Measurement;

using AwesomeAssertions;
using global::AppShell.Avalonia.Benchmarks.Measurement;
using global::AppShell.Avalonia.Benchmarks.Navigation;

public sealed class RenderPointTests
{
    [Fact]
    public void Capture_TargetDrawnBeforeApiCompletion_KeepsFirstPaint()
    {
        // Arrange
        var point = new RenderPoint();

        // Act
        point.Capture(Operation.Push, false, 115, 64, 0);
        point.Capture(Operation.Push, true, 140, 128, 1);

        // Assert
        point.Timestamp.Should().Be(115);
        point.Bytes.Should().Be(64);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Capture_PaintDuringRefusal_WaitsForTheDecision(bool deferred)
    {
        // Arrange
        var operation = deferred ? Operation.DeferredReject : Operation.Reject;
        var point = new RenderPoint();

        // Act
        point.Capture(operation, false, 115, 64, 0);
        point.Capture(operation, true, 140, 128, 1);

        // Assert
        point.Timestamp.Should().Be(140);
        point.Bytes.Should().Be(128);
    }
}

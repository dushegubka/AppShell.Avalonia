namespace AppShell.Avalonia.Orbita.Tests.Telemetry;

using global::AppShell.Avalonia.Orbita.Telemetry;
using AwesomeAssertions;

public sealed class TelemetryTests
{
    [Fact]
    public void Vector12_CurrentPass_ExplainsBothTheDropAndTheSelectedArray()
    {
        // Arrange
        var reading = Fleet.Vector12;

        // Act
        var power = reading.Total;
        var deviation = reading.DeviationPercent;

        // Assert
        power.Should().Be(1.84m);
        deviation.Should().Be(-12.4m);
        reading.PanelA.Should().Be(1.05m);
        reading.PanelB.Should().Be(0.79m);
        reading.Trace.Last().Should().Be(power);
    }

    [Fact]
    public void Compare_AlternateVehicle_KeepsSeriesAndLabelsConsistent()
    {
        // Arrange
        var other = Fleet.All.Last();

        // Act
        var readings = other.Trace;

        // Assert
        other.Should().NotBeSameAs(Fleet.Vector12);
        readings.Should().HaveCount(61);
        readings[^1].Should().Be(other.PanelA + other.PanelB);
    }
}

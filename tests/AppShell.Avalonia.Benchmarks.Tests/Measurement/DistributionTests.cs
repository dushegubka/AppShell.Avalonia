namespace AppShell.Avalonia.Benchmarks.Tests.Measurement;

using AwesomeAssertions;
using global::AppShell.Avalonia.Benchmarks.Measurement;

public sealed class DistributionTests
{
    [Fact]
    public void Calculate_UnorderedIncludesOutlier_UsesNearestRankAndPreservesSamples()
    {
        // Arrange
        var samples = Enumerable.Range(1, 20).Reverse().Select(value => (double)value).ToArray();
        samples[0] = 1000;

        // Act
        var distribution = Distribution.Calculate(samples);

        // Assert
        distribution.Median.Should().Be(10);
        distribution.P95.Should().Be(19);
        samples[0].Should().Be(1000);
    }

    [Fact]
    public void Calculate_EmptyRun_IsNotReportedAsZeroLatency()
    {
        // Arrange
        var samples = Array.Empty<double>();

        // Act
        var calculate = () => Distribution.Calculate(samples);

        // Assert
        calculate.Should().Throw<ArgumentException>();
    }
}

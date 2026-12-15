namespace AppShell.Avalonia.Benchmarks.Tests.Measurement;

using AwesomeAssertions;
using global::AppShell.Avalonia.Benchmarks.Measurement;
using global::AppShell.Avalonia.Benchmarks.Navigation;
using global::AppShell.Avalonia.Benchmarks.Reporting;

public sealed class BatchSamplesTests
{
    private static readonly Batch _batch = new(1, 2, Mode.Native, 1, 1);

    [Fact]
    public void Record_Warmup_DoesNotSkewResults()
    {
        // Arrange
        var samples = new BatchSamples(_batch);

        // Act
        Fill(samples);

        // Assert
        samples.Samples.Should().HaveCount(6);
        samples.Samples.Select(item => item.ApiBytes).Should().Equal(6, 7, 8, 9, 10, 11);
        samples.IsComplete.Should().BeTrue();
    }

    [Fact]
    public void Write_CompleteCycle_SeparatesApiFromRenderAndPreservesPrecision()
    {
        // Arrange
        var samples = new BatchSamples(_batch);
        Fill(samples);

        // Act
        var report = Reports.Create([samples]);

        // Assert
        report.Navigation.Should().Contain("1,2,Native,Push,6,6.250,96,12.5000,0,456.00,552.00");
        report.Summary.Should().Contain("Native,Push,1,6.250,6.250,12.5000,12.5000,6,96");
    }

    [Fact]
    public void Write_IncompleteBatch_DoesNotProduceAValidResult()
    {
        // Arrange
        var partial = new BatchSamples(_batch);

        // Act
        var write = () => Reports.Create([partial]);

        // Assert
        write.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void Record_WrongOperation_RejectsCorruptSequence()
    {
        // Arrange
        var samples = new BatchSamples(_batch);

        // Act
        var record = () => samples.Record(new Sample(Operation.Back, 0, 0, 0, 0, 0, 480, 540));

        // Assert
        record.Should().Throw<InvalidOperationException>();
        samples.IsComplete.Should().BeFalse();
    }

    private static void Fill(BatchSamples samples)
    {
        for (var i = 0; i < _batch.WarmupCount + _batch.SampleCount; i++)
        {
            samples.Record(new Sample(_batch.OperationAt(i), i, i + 0.25, 96, 12.5, 0, 456, 552));
        }
    }
}

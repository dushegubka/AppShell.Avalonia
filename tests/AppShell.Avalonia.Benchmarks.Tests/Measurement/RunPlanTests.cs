namespace AppShell.Avalonia.Benchmarks.Tests.Measurement;

using AwesomeAssertions;
using global::AppShell.Avalonia.Benchmarks.Measurement;
using global::AppShell.Avalonia.Benchmarks.Navigation;

public sealed class RunPlanTests
{
    [Theory]
    [InlineData(true, 7)]
    [InlineData(false, 5)]
    public void FullRun_RotatesEveryModeThroughEveryPosition(bool separateWindow, int count)
    {
        // Arrange
        var modes = Enum.GetValues<Mode>()
            .Where(mode => separateWindow || mode is not (Mode.OtherWindow or Mode.OtherWindowIdle)).ToArray();

        // Act
        var batches = RunPlan.Create(separateWindow, smoke: false);

        // Assert
        batches.Should().HaveCount(count * count);
        foreach (var group in batches.GroupBy(batch => batch.Round))
        {
            group.Select(batch => batch.Mode).Should().BeEquivalentTo(modes);
        }

        foreach (var group in batches.GroupBy(batch => batch.Position))
        {
            group.Select(batch => batch.Mode).Should().BeEquivalentTo(modes);
        }
    }

    [Fact]
    public void SmokeRun_ExcludesWarmupAndEndsEachCycleAtTheRoot()
    {
        // Arrange
        var batches = RunPlan.Create(separateWindow: false, smoke: true);

        // Act
        var batch = batches.First();
        var cycle = Enumerable.Range(0, batch.SampleCount).Select(batch.OperationAt);

        // Assert
        batches.Should().HaveCount(5);
        batch.WarmupCount.Should().BePositive();
        cycle.Should().Equal(Operation.Push, Operation.Back, Operation.SelectSecond, Operation.SelectFirst,
            Operation.Reject, Operation.DeferredReject);
        batch.OperationAt(batch.WarmupCount).Should().Be(Operation.Push);
    }
}

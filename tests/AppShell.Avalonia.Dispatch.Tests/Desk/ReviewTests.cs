namespace AppShell.Avalonia.Dispatch.Tests.Desk;

using AwesomeAssertions;
using global::AppShell.Avalonia.Dispatch.Operations;
using global::AppShell.Avalonia.Dispatch.ViewModels.Review;

public sealed class ReviewTests
{
    [Fact]
    public void ResolveInOtherWindow_UpdatesComparisonAndDropsStaleSelection()
    {
        // Arrange
        var shift = new DispatchShift();
        using var left = new ReviewViewModel(shift);
        using var right = new ReviewViewModel(shift);
        var selected = shift.Requests.Last();
        right.SelectCommand.Execute(selected);
        var detail = right.Comparison!;

        // Act
        shift.Resolve(selected, true);

        // Assert
        left.Comparison.Should().NotBeNull();
        right.Comparison!.Ticket.Should().BeSameAs(shift.Requests.Single());
        detail.Stops.Should().HaveCount(7);
        detail.Stops.Last().After.Should().Be(shift.Find(selected.Draft.Run.Number).ArrivalText);
        detail.Stops.Last().Before.Should().Be(selected.Draft.Run.ArrivalText);
        shift.Resolve(shift.Requests.Single(), false);
        left.Comparison.Should().BeNull();
        right.Comparison.Should().BeNull();
        shift.Reset();
        right.Comparison.Should().NotBeNull();
    }
}

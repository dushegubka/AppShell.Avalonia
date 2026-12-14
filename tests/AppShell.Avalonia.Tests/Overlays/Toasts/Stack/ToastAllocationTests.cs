namespace AppShell.Avalonia.Tests.Overlays.Toasts.Stack;

using global::Avalonia.Headless.XUnit;
using global::Avalonia.Threading;
using AwesomeAssertions;
using global::AppShell.Avalonia.Overlays.Toasts.Stack;
using global::AppShell.Avalonia.Tests.Overlays.Toasts.Stack.Support;

public sealed class ToastAllocationTests
{
    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task FullStack_OrdinaryToastAllocationsDoNotGrowWithBacklog(bool useFifoPolicy)
    {
        // Arrange
        await using var fixture = new ToastTimingFixture(2);
        if (useFifoPolicy)
        {
            fixture.Host.ToastStackPolicy = ToastStackPolicies.Fifo;
        }

        _ = fixture.Session.Toasts.ShowAsync("first notification");
        _ = fixture.Session.Toasts.ShowAsync("second notification");
        Dispatcher.UIThread.RunJobs();
        _ = MeasureQueuedToastBurst(fixture);
        var shortQueueBytes = MeasureQueuedToastBurst(fixture);

        for (var index = 0; index < 64; index++)
        {
            _ = fixture.Session.Toasts.ShowAsync("queued notification");
        }

        Dispatcher.UIThread.RunJobs();

        // Act
        var longQueueBytes = MeasureQueuedToastBurst(fixture);

        // Assert
        longQueueBytes.Should().BeLessThanOrEqualTo(shortQueueBytes + 2048,
            "enqueueing five notifications should not allocate in proportion to the backlog");
        fixture.Host.Toasts.Select(toast => toast.Content).Should()
            .Equal("first notification", "second notification");
    }

    private static long MeasureQueuedToastBurst(ToastTimingFixture fixture)
    {
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var index = 0; index < 5; index++)
        {
            _ = fixture.Session.Toasts.ShowAsync("queued notification");
        }

        Dispatcher.UIThread.RunJobs();
        return GC.GetAllocatedBytesForCurrentThread() - before;
    }
}

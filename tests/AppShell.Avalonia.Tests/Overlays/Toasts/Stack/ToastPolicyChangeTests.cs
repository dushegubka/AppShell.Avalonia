namespace AppShell.Avalonia.Tests.Overlays.Toasts.Stack;

using global::Avalonia;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Threading;
using AwesomeAssertions;
using global::AppShell.Avalonia.Overlays.Results;
using global::AppShell.Avalonia.Overlays.Toasts;
using global::AppShell.Avalonia.Overlays.Toasts.Stack;
using global::AppShell.Avalonia.Tests.Overlays.Toasts.Stack.Support;

public sealed class ToastPolicyChangeTests
{
    [AvaloniaFact]
    public async Task PolicyChangeDuringPriorityEvaluation_ReevaluatesWithoutRemovingTheToastTwice()
    {
        // Arrange
        await using var fixture = new ToastTimingFixture(0);
        _ = fixture.Session.Toasts.ShowAsync("waiting");
        Dispatcher.UIThread.RunJobs();
        fixture.Host.ToastStackPolicy =
            new CallbackPolicy(() => fixture.Host.ToastStackPolicy = ToastStackPolicies.Fifo);

        // Act
        fixture.Host.MaxVisibleToasts = 1;
        Dispatcher.UIThread.RunJobs();

        // Assert
        fixture.Host.ToastStackPolicy.Should().BeSameAs(ToastStackPolicies.Fifo);
        fixture.Host.Toasts.Should().ContainSingle().Which.Content.Should().Be("waiting");
    }

    [AvaloniaFact]
    public async Task PolicyOrder_RejectsDeferredInvalidPolicyAndRestoresLastValidOrder()
    {
        // Arrange
        await using var fixture = new ToastTimingFixture(0);
        _ = fixture.Session.Toasts.ShowAsync("waiting");
        Dispatcher.UIThread.RunJobs();
        var invalidPolicy = ToastStackPolicies.OrderBy(static _ => []);
        fixture.Host.ToastStackPolicy = new CallbackPolicy(() => fixture.Host.ToastStackPolicy = invalidPolicy);

        // Act
        fixture.Host.MaxVisibleToasts = 1;
        Dispatcher.UIThread.RunJobs();

        // Assert
        fixture.Host.ToastStackPolicy.Should().BeSameAs(ToastStackPolicies.InteractiveFirst);
        fixture.Host.Toasts.Should().ContainSingle().Which.Content.Should().Be("waiting");
    }

    [AvaloniaFact]
    public async Task CustomPreemption_GivesTheFreedSlotToTheApprovedToast()
    {
        // Arrange
        await using var fixture = new ToastTimingFixture(1);
        fixture.Host.ToastStackPolicy = ToastStackPolicies.Fifo;
        var visible = new ToastTimingNotice(0, false);
        var blocked = new ToastTimingNotice(3, false);
        var permitted = new ToastTimingNotice(2, true);
        _ = fixture.Session.Toasts.ShowAsync<ToastTimingNotice, bool>(visible, static context => context.Input);
        _ = fixture.Session.Toasts.ShowAsync<ToastTimingNotice, bool>(blocked, static context => context.Input);
        _ = fixture.Session.Toasts.ShowAsync<ToastTimingNotice, bool>(permitted, static context => context.Input);
        Dispatcher.UIThread.RunJobs();

        // Act
        fixture.Host.ToastStackPolicy = new NoticePriorityPolicy();

        // Assert
        fixture.Host.Toasts.Should().ContainSingle().Which.Content.Should().BeSameAs(permitted);
    }

    [AvaloniaFact]
    public async Task ReplacingQueuedKey_EvaluatesItsNewPriorityImmediately()
    {
        // Arrange
        await using var fixture = new ToastTimingFixture(1);
        fixture.Host.ToastStackPolicy = new PositionPriorityPolicy();
        var key = new ToastKey("progress");
        var visible = fixture.Session.Toasts.ShowAtAsync(new Point(5, 0), "visible");
        var pending = fixture.Session.Toasts.ShowAtAsync(new Point(3, 0), key, "pending");
        Dispatcher.UIThread.RunJobs();

        // Act
        _ = fixture.Session.Toasts.ShowAtAsync(new Point(7, 0), key, "replacement");
        Dispatcher.UIThread.RunJobs();

        // Assert
        (await pending.WaitAsync(TimeSpan.FromSeconds(5))).Should().Be(OverlayDismissal.Replaced);
        fixture.Host.Toasts.Should().ContainSingle().Which.Content.Should().Be("replacement");
        visible.IsCompleted.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task ReplacingVisibleKey_ReevaluatesWhetherAQueuedToastCanPreempt()
    {
        // Arrange
        await using var fixture = new ToastTimingFixture(1);
        fixture.Host.ToastStackPolicy = new PositionPriorityPolicy();
        var key = new ToastKey("progress");
        var visible = fixture.Session.Toasts.ShowAtAsync(new Point(7, 0), key, "visible");
        _ = fixture.Session.Toasts.ShowAtAsync(new Point(5, 0), "pending");
        Dispatcher.UIThread.RunJobs();

        // Act
        var replacement = fixture.Session.Toasts.ShowAtAsync(new Point(3, 0), key, "replacement");
        Dispatcher.UIThread.RunJobs();

        // Assert
        (await visible.WaitAsync(TimeSpan.FromSeconds(5))).Should().Be(OverlayDismissal.Replaced);
        fixture.Host.Toasts.Should().ContainSingle().Which.Content.Should().Be("pending");
        replacement.IsCompleted.Should().BeFalse();
    }
}

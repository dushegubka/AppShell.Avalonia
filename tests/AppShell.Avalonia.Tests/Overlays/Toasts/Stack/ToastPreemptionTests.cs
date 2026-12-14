namespace AppShell.Avalonia.Tests.Overlays.Toasts.Stack;

using global::Avalonia.Headless.XUnit;
using global::Avalonia.Threading;
using AwesomeAssertions;
using global::AppShell.Avalonia.Overlays.Results;
using global::AppShell.Avalonia.Overlays.Toasts.Stack;
using global::AppShell.Avalonia.Tests.Overlays.Toasts.Stack.Support;

public sealed class ToastPreemptionTests
{
    [AvaloniaFact]
    public async Task InteractiveToast_PreemptsNewestOrdinaryToastAndPreservesItsRemainingTime()
    {
        // Arrange
        await using var fixture = new ToastTimingFixture(2);
        fixture.Host.MaxVisibleInteractiveToasts = 1;
        var duration = TimeSpan.FromSeconds(10);
        _ = fixture.Session.Toasts.ShowAsync("first notification", duration);
        var displaced = fixture.Session.Toasts.ShowAsync("second notification", duration);
        _ = fixture.Session.Toasts.ShowAsync("waiting notification", duration);
        Dispatcher.UIThread.RunJobs();
        var originalTimer = fixture.Clock.Timers[1];
        fixture.Clock.Advance(TimeSpan.FromSeconds(3));

        // Act
        string[]? visibleOnNextJob = null;
        var input = fixture.Session.Toasts.ShowAsync<string, bool>("input", context =>
        {
            Dispatcher.UIThread.Post(
                () => { visibleOnNextJob = fixture.Host.Toasts.Select(toast => (string)toast.Content).ToArray(); },
                DispatcherPriority.Send);
            return context.Input;
        });
        Dispatcher.UIThread.RunJobs();

        // Assert
        visibleOnNextJob.Should().Equal("first notification", "input");
        originalTimer.IsDisposed.Should().BeTrue();
        displaced.IsCompleted.Should().BeFalse();

        // Act
        await fixture.Session.Navigation.GoBackAsync();

        // Assert
        (await input.WaitAsync(TimeSpan.FromSeconds(5))).Should()
            .Be(new OverlayResult<bool>.Closed(OverlayDismissal.Dismissed));
        fixture.Host.Toasts.Select(toast => toast.Content).Should().Equal("first notification", "second notification");
        fixture.Clock.Timers.Last().Delay.Should().Be(TimeSpan.FromSeconds(7));
    }

    [AvaloniaFact]
    public async Task FifoPolicy_KeepsAnInteractiveToastQueuedUntilThereIsRoom()
    {
        // Arrange
        await using var fixture = new ToastTimingFixture(1);
        fixture.Host.ToastStackPolicy = ToastStackPolicies.Fifo;
        var notification = fixture.Session.Toasts.ShowAsync("notification");
        var input = fixture.Session.Toasts.ShowAsync<string, bool>("input", static context => context.Input);
        Dispatcher.UIThread.RunJobs();

        // Assert
        fixture.Host.Toasts.Should().ContainSingle().Which.Content.Should().Be("notification");
        input.IsCompleted.Should().BeFalse();

        // Act
        fixture.Host.Toasts[0].DismissCommand.Execute(null);

        // Assert
        (await notification.WaitAsync(TimeSpan.FromSeconds(5))).Should().Be(OverlayDismissal.Dismissed);
        fixture.Host.Toasts.Should().ContainSingle().Which.Content.Should().Be("input");
    }

    [AvaloniaFact]
    public async Task OrdinaryArrival_WhenPolicyChangeHasDeferredReconciliation_AdmitsWaitingInputImmediately()
    {
        // Arrange
        await using var fixture = new ToastTimingFixture(1);
        fixture.Host.ToastStackPolicy = ToastStackPolicies.Fifo;
        _ = fixture.Session.Toasts.ShowAsync("first notification");
        _ = fixture.Session.Toasts.ShowAsync<string, bool>("waiting input", static context => context.Input);
        Dispatcher.UIThread.RunJobs();

        // Act
        object? visibleOnNextJob = null;
        fixture.Host.ToastStackPolicy = ToastStackPolicies.OrderBy(toasts =>
        {
            _ = fixture.Session.Toasts.ShowAsync("second notification");
            Dispatcher.UIThread.Post(() => { visibleOnNextJob = fixture.Host.Toasts.Single().Content; });
            fixture.Host.ToastStackPolicy = ToastStackPolicies.InteractiveFirst;
            return toasts;
        });
        Dispatcher.UIThread.RunJobs();

        // Assert
        visibleOnNextJob.Should().Be("waiting input");
    }

    [AvaloniaFact]
    public async Task CustomPolicy_OrdinaryArrivalCanPreemptWhenStackIsFull()
    {
        // Arrange
        await using var fixture = new ToastTimingFixture(1);
        fixture.Host.ToastStackPolicy = ToastStackPolicies.OrderBy(
            static toasts => toasts.OrderByDescending(static toast => toast.ArrivalOrder),
            static (_, _) => true);
        var first = fixture.Session.Toasts.ShowAsync("first notification");
        Dispatcher.UIThread.RunJobs();

        // Act
        _ = fixture.Session.Toasts.ShowAsync("second notification");
        Dispatcher.UIThread.RunJobs();

        // Assert
        fixture.Host.Toasts.Should().ContainSingle().Which.Content.Should().Be("second notification");
        first.IsCompleted.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task CustomPolicy_ControlsPriorityAndWhetherToastsCanBeDisplaced()
    {
        // Arrange
        await using var fixture = new ToastTimingFixture(1);
        fixture.Host.ToastStackPolicy = new NotificationsFirstPolicy(allowPreemption: false);
        var input = fixture.Session.Toasts.ShowAsync<string, bool>("input", static context => context.Input);
        _ = fixture.Session.Toasts.ShowAsync("notification");
        Dispatcher.UIThread.RunJobs();
        fixture.Host.Toasts.Should().ContainSingle().Which.Content.Should().Be("input");

        // Act
        fixture.Host.ToastStackPolicy = new NotificationsFirstPolicy(allowPreemption: true);

        // Assert
        fixture.Host.Toasts.Should().ContainSingle().Which.Content.Should().Be("notification");
        input.IsCompleted.Should().BeFalse();

        // Act
        fixture.Host.Toasts[0].DismissCommand.Execute(null);

        // Assert
        fixture.Host.Toasts.Should().ContainSingle().Which.Content.Should().Be("input");
        input.IsCompleted.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task ChangingToFifo_RestoresOriginalArrivalOrderAfterRequeue()
    {
        // Arrange
        await using var fixture = new ToastTimingFixture(0);
        fixture.Host.ToastStackPolicy = new NotificationsFirstPolicy(allowPreemption: true);
        _ = fixture.Session.Toasts.ShowAsync<string, bool>("first", static context => context.Input);
        _ = fixture.Session.Toasts.ShowAsync("second");
        Dispatcher.UIThread.RunJobs();
        fixture.Host.MaxVisibleToasts = 1;
        fixture.Host.Toasts.Should().ContainSingle().Which.Content.Should().Be("second");

        // Act
        fixture.Host.MaxVisibleToasts = 0;
        fixture.Host.ToastStackPolicy = ToastStackPolicies.Fifo;
        fixture.Host.MaxVisibleToasts = 1;

        // Assert
        fixture.Host.Toasts.Should().ContainSingle().Which.Content.Should().Be("first");
    }

    [AvaloniaFact]
    public async Task CustomPolicy_ReplacesInteractiveToastWithinTheSameQuota()
    {
        // Arrange
        await using var fixture = new ToastTimingFixture(2);
        fixture.Host.MaxVisibleInteractiveToasts = 1;
        fixture.Host.ToastStackPolicy = new FormPriorityPolicy();
        var original = new PriorityForm(1);
        var urgent = new PriorityForm(2);
        var first = fixture.Session.Toasts.ShowAsync<PriorityForm, bool>(original, static context => context.Input);
        Dispatcher.UIThread.RunJobs();

        // Act
        _ = fixture.Session.Toasts.ShowAsync<PriorityForm, bool>(urgent, static context => context.Input);
        Dispatcher.UIThread.RunJobs();

        // Assert
        fixture.Host.Toasts.Should().ContainSingle().Which.Content.Should().BeSameAs(urgent);
        first.IsCompleted.Should().BeFalse();
    }
}

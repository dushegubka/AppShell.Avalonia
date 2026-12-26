namespace AppShell.Avalonia.Tests.Overlays.Toasts.Stack;

using global::Avalonia.Headless.XUnit;
using global::Avalonia.Threading;
using AwesomeAssertions;
using global::AppShell.Avalonia.Overlays.Results;
using global::AppShell.Avalonia.Overlays.Toasts.Stack;
using global::AppShell.Avalonia.Tests.Overlays.Toasts.Stack.Support;

public sealed class ToastOrderTests
{
    [AvaloniaFact]
    public async Task PolicyOrder_DeterminesAdmissionAndTrimming()
    {
        // Arrange
        await using var fixture = new ToastTimingFixture(0);
        fixture.Host.ToastStackPolicy =
            ToastStackPolicies.OrderBy(static toasts => toasts.OrderByDescending(toast => toast.ArrivalOrder));
        _ = fixture.Session.Toasts.ShowAsync("first");
        _ = fixture.Session.Toasts.ShowAsync("second");
        _ = fixture.Session.Toasts.ShowAsync("third");
        Dispatcher.UIThread.RunJobs();

        // Act
        fixture.Host.MaxVisibleToasts = 2;

        // Assert
        fixture.Host.Toasts.Select(toast => toast.Content).Should().Equal("third", "second");

        // Act
        fixture.Host.MaxVisibleToasts = 1;

        // Assert
        fixture.Host.Toasts.Should().ContainSingle().Which.Content.Should().Be("third");
    }

    [AvaloniaFact]
    public async Task PolicyOrder_PreemptsFromTheEndOfItsOrder()
    {
        // Arrange
        await using var fixture = new ToastTimingFixture(2);
        fixture.Host.ToastStackPolicy = ToastStackPolicies.OrderBy(NewestInputFirst,
            static (incoming, visible) => incoming.IsInteractive && !visible.IsInteractive);
        var first = fixture.Session.Toasts.ShowAsync("older");
        _ = fixture.Session.Toasts.ShowAsync("newer");
        Dispatcher.UIThread.RunJobs();

        // Act
        _ = fixture.Session.Toasts.ShowAsync<string, bool>("input", static context => context.Input);
        Dispatcher.UIThread.RunJobs();

        // Assert
        fixture.Host.Toasts.Select(toast => toast.Content).Should().Equal("newer", "input");
        first.IsCompleted.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task PolicyOrder_SkipsAnInteractiveToastWhenItsQuotaIsFull()
    {
        // Arrange
        await using var fixture = new ToastTimingFixture(0);
        fixture.Host.MaxVisibleInteractiveToasts = 1;
        fixture.Host.ToastStackPolicy = ToastStackPolicies.OrderBy(NewestInputFirst);
        _ = fixture.Session.Toasts.ShowAsync<string, bool>("older input", static context => context.Input);
        _ = fixture.Session.Toasts.ShowAsync("notification");
        _ = fixture.Session.Toasts.ShowAsync<string, bool>("newer input", static context => context.Input);
        Dispatcher.UIThread.RunJobs();

        // Act
        fixture.Host.MaxVisibleToasts = 2;

        // Assert
        fixture.Host.Toasts.Select(toast => toast.Content).Should().Equal("newer input", "notification");
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task PolicyOrder_RejectsDuplicatesOrOmissionsBeforeChangingVisibleToasts(bool duplicate)
    {
        // Arrange
        await using var fixture = new ToastTimingFixture(1);
        var originalPolicy = fixture.Host.ToastStackPolicy;
        var visible = fixture.Session.Toasts.ShowAsync("visible");
        _ = fixture.Session.Toasts.ShowAsync("waiting");
        Dispatcher.UIThread.RunJobs();

        // Act
        Action setPolicy = () =>
            fixture.Host.ToastStackPolicy =
                ToastStackPolicies.OrderBy(toasts => duplicate ? toasts.Append(toasts[0]) : toasts.Skip(1));

        // Assert
        setPolicy.Should().Throw<InvalidOperationException>().WithMessage("*exactly once*");
        fixture.Host.ToastStackPolicy.Should().BeSameAs(originalPolicy);
        fixture.Host.Toasts.Should().ContainSingle().Which.Content.Should().Be("visible");

        // Act
        fixture.Host.Toasts[0].DismissCommand.Execute(null);

        // Assert
        (await visible.WaitAsync(TimeSpan.FromSeconds(5))).Should().Be(OverlayDismissal.Dismissed);
        fixture.Host.Toasts.Should().ContainSingle().Which.Content.Should().Be("waiting");
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task OrderFailure_DuringRemoval_CompletesDismissalAndResumesQueue(bool timeout)
    {
        // Arrange
        await using var fixture = new ToastTimingFixture(1);
        var host = fixture.Host;
        host.ToastStackPolicy = ToastStackPolicies.Fifo;
        var first = fixture.Session.Toasts.ShowAsync("first", TimeSpan.FromSeconds(1));
        var second = fixture.Session.Toasts.ShowAsync("second");
        var third = fixture.Session.Toasts.ShowAsync("third");
        Dispatcher.UIThread.RunJobs();
        host.ToastStackPolicy = ToastStackPolicies.OrderBy(static items =>
            items.Count == 2 ? throw new InvalidOperationException("order failed") : items);

        // Act
        if (timeout)
        {
            fixture.Clock.Advance(TimeSpan.FromSeconds(2));
            fixture.Clock.Timers.Single().InvokeCallback();
        }
        else
        {
            host.Toasts.Single().DismissCommand.Execute(null);
        }

        Dispatcher.UIThread.RunJobs();

        // Assert
        host.Toasts.Should().ContainSingle().Which.Content.Should().Be("second");
        (await first.WaitAsync(TimeSpan.FromSeconds(5))).Should()
            .Be(timeout ? OverlayDismissal.TimedOut : OverlayDismissal.Dismissed);
        second.IsCompleted.Should().BeFalse();
        third.IsCompleted.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task CanPreemptFailure_WhenInstallingPolicy_RestoresQueueAndPropagatesError()
    {
        // Arrange
        await using var fixture = new ToastTimingFixture(1);
        var host = fixture.Host;
        host.ToastStackPolicy = ToastStackPolicies.Fifo;
        _ = fixture.Session.Toasts.ShowAsync("first");
        _ = fixture.Session.Toasts.ShowAsync("second");
        Dispatcher.UIThread.RunJobs();

        // Act
        Action setPolicy = () => host.ToastStackPolicy = ToastStackPolicies.OrderBy(NewestInputFirst,
            static (_, _) => throw new InvalidOperationException("preemption failed"));

        // Assert
        setPolicy.Should().Throw<InvalidOperationException>().WithMessage("preemption failed");
        Dispatcher.UIThread.RunJobs();
        host.ToastStackPolicy.Should().BeSameAs(ToastStackPolicies.Fifo);
        host.Toasts.Should().ContainSingle().Which.Content.Should().Be("first");
        host.Toasts[0].DismissCommand.Execute(null);
        Dispatcher.UIThread.RunJobs();
        host.Toasts.Should().ContainSingle().Which.Content.Should().Be("second");
    }

    [AvaloniaFact]
    public async Task InvalidOrder_FirstEvaluationRestoresIdleFifo()
    {
        // Arrange
        await using var fixture = new ToastTimingFixture(1);
        var host = fixture.Host;
        host.ToastStackPolicy = ToastStackPolicies.Fifo;
        _ = fixture.Session.Toasts.ShowAsync("first");
        Dispatcher.UIThread.RunJobs();
        host.ToastStackPolicy = ToastStackPolicies.OrderBy(static _ => []);

        // Act
        _ = fixture.Session.Toasts.ShowAsync<string, bool>("input", static context => context.Input);
        Dispatcher.UIThread.RunJobs();

        // Assert
        host.ToastStackPolicy.Should().BeSameAs(ToastStackPolicies.Fifo);
        host.Toasts.Should().ContainSingle().Which.Content.Should().Be("first");
    }

    [AvaloniaFact]
    public async Task OrderFailure_WhenFallbackAlsoFails_ResumesWithBuiltInPolicy()
    {
        // Arrange
        await using var fixture = new ToastTimingFixture(1);
        var host = fixture.Host;
        host.ToastStackPolicy = ToastStackPolicies.OrderBy(static _ => []);
        host.ToastStackPolicy = ToastStackPolicies.OrderBy(static items =>
            items.Where(static _ => throw new InvalidOperationException("deferred order failed")));

        // Act
        _ = fixture.Session.Toasts.ShowAsync("first");
        _ = fixture.Session.Toasts.ShowAsync("second");
        Dispatcher.UIThread.RunJobs();

        // Assert
        host.ToastStackPolicy.Should().BeSameAs(ToastStackPolicies.InteractiveFirst);
        host.Toasts.Should().ContainSingle().Which.Content.Should().Be("first");
        host.Toasts[0].DismissCommand.Execute(null);
        Dispatcher.UIThread.RunJobs();
        host.Toasts.Should().ContainSingle().Which.Content.Should().Be("second");
    }

    [AvaloniaFact]
    public async Task OrderFailure_WhenPreviousPlanCannotClassify_StopsAfterOneRollback()
    {
        // Arrange
        await using var fixture = new ToastTimingFixture(1);
        var host = fixture.Host;
        var failures = 0;
        host.ToastStackPolicy = ToastStackPolicies.Custom(static (_, _) => throw new InvalidOperationException(),
            appliesTo: _ =>
            {
                // Bound retries even when the broken implementation keeps posting work.
                if (++failures <= 3)
                {
                    throw new InvalidOperationException("plan rejected the new input");
                }

                return false;
            });
        host.ToastStackPolicy = ToastStackPolicies.OrderBy(static _ => []);

        // Act
        _ = fixture.Session.Toasts.ShowAsync("first");
        _ = fixture.Session.Toasts.ShowAsync("second");
        Dispatcher.UIThread.RunJobs();

        // Assert
        failures.Should().Be(1);
        host.ToastStackPolicy.Should().BeSameAs(ToastStackPolicies.InteractiveFirst);
        host.Toasts.Should().ContainSingle().Which.Content.Should().Be("first");
        host.Toasts[0].DismissCommand.Execute(null);
        Dispatcher.UIThread.RunJobs();
        host.Toasts.Should().ContainSingle().Which.Content.Should().Be("second");
    }

    private static IEnumerable<ToastStackItem> NewestInputFirst(IReadOnlyList<ToastStackItem> toasts) =>
        toasts.OrderByDescending(toast => toast.IsInteractive).ThenByDescending(toast => toast.ArrivalOrder);
}

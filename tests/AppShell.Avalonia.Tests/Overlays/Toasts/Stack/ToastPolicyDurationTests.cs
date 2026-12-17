namespace AppShell.Avalonia.Tests.Overlays.Toasts.Stack;

using System.Collections.Specialized;
using global::Avalonia;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Threading;
using AwesomeAssertions;
using global::AppShell.Avalonia.Overlays.Toasts;
using global::AppShell.Avalonia.Overlays.Toasts.Plans;
using global::AppShell.Avalonia.Overlays.Toasts.Stack;
using global::AppShell.Avalonia.Tests.Overlays.Toasts.Stack.Support;

public sealed class ToastPolicyDurationTests
{
    [AvaloniaTheory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public async Task PolicyDefaultDuration_AppliesOnlyToMatchingTextToasts(bool keyed, bool positioned)
    {
        // Arrange
        var sessionDuration = TimeSpan.FromSeconds(6);
        var policyDuration = TimeSpan.FromSeconds(12);
        await using var fixture = new ToastTimingFixture(2, sessionDuration);
        fixture.Host.ToastStackPolicy = ToastStackPolicies.Custom(
            static (snapshot, _) => new([snapshot.Items.Single().Id], []),
            appliesTo: static toast => Equals(toast.Content, "review"),
            defaultDuration: policyDuration);

        // Act
        var toasts = fixture.Session.Toasts;
        var key = new ToastKey("notice");
        var position = new Point(20, 40);
        _ = toasts.ShowAsync("ordinary");
        _ = (keyed, positioned) switch
        {
            (false, false) => toasts.ShowAsync("review"),
            (false, true) => toasts.ShowAtAsync(position, "review"),
            (true, false) => toasts.ShowAsync(key, "review"),
            (true, true) => toasts.ShowAtAsync(position, key, "review")
        };
        Dispatcher.UIThread.RunJobs();

        // Assert
        fixture.Host.Toasts.Select(toast => toast.Content).Should().Equal("ordinary", "review");
        fixture.Clock.Timers.Select(timer => timer.Delay).Should().Equal(sessionDuration, policyDuration);
    }

    [AvaloniaFact]
    public async Task PolicyDefaultDuration_ExistingFactoryWithoutPolicyDurationUsesSessionDuration()
    {
        // Arrange
        var sessionDuration = TimeSpan.FromSeconds(6);
        await using var fixture = new ToastTimingFixture(1, sessionDuration);
        Func<ToastStackSnapshot, CancellationToken, ToastStackPlan> decide =
            static (snapshot, _) => new([snapshot.Items.Single().Id], []);
        fixture.Host.ToastStackPolicy = ToastStackPolicies.Custom(decide, defaultDuration: null);

        // Act
        _ = fixture.Session.Toasts.ShowAsync("review");
        Dispatcher.UIThread.RunJobs();

        // Assert
        fixture.Clock.Timers.Should().ContainSingle().Which.Delay.Should().Be(sessionDuration);
    }

    [AvaloniaFact]
    public async Task PolicyDefaultDuration_ExplicitDurationStillHasPriority()
    {
        // Arrange
        await using var fixture = new ToastTimingFixture(1, TimeSpan.FromSeconds(6));
        fixture.Host.ToastStackPolicy = ToastStackPolicies.Custom(
            decide: static (snapshot, _) => new([snapshot.Items.Single().Id], []),
            defaultDuration: TimeSpan.FromSeconds(12));
        var explicitDuration = TimeSpan.FromSeconds(3);

        // Act
        _ = fixture.Session.Toasts.ShowAsync("review", duration: explicitDuration);
        Dispatcher.UIThread.RunJobs();

        // Assert
        fixture.Clock.Timers.Should().ContainSingle().Which.Delay.Should().Be(explicitDuration);
    }

    [AvaloniaFact]
    public async Task PolicyDefaultDuration_DoesNotExpireInteractiveToastsWithoutExplicitDuration()
    {
        // Arrange
        await using var fixture = new ToastTimingFixture(1);
        fixture.Host.ToastStackPolicy = ToastStackPolicies.Custom(
            decide: static (snapshot, _) => new([snapshot.Items.Single().Id], []),
            defaultDuration: TimeSpan.FromSeconds(12));

        // Act
        var input = fixture.Session.Toasts.ShowAsync<string, bool>("input", static context => context.Input);
        Dispatcher.UIThread.RunJobs();

        // Assert
        fixture.Host.Toasts.Should().ContainSingle().Which.Content.Should().Be("input");
        fixture.Clock.Timers.Should().BeEmpty();
        input.IsCompleted.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task PolicyDefaultDuration_BackgroundCalculationDoesNotStartSelectedToastTimer()
    {
        // Arrange
        var sessionDuration = TimeSpan.FromSeconds(6);
        var policyDuration = TimeSpan.FromSeconds(12);
        var timeout = TimeSpan.FromSeconds(5);
        await using var fixture = new ToastTimingFixture(2, sessionDuration);
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var reviewVisible = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        ((INotifyCollectionChanged)fixture.Host.Toasts).CollectionChanged += (_, _) =>
        {
            if (fixture.Host.Toasts.Any(toast => Equals(toast.Content, "review")))
            {
                reviewVisible.TrySetResult();
            }
        };
        fixture.Host.ToastStackPolicy = ToastStackPolicies.Custom(
            appliesTo: static toast => Equals(toast.Content, "review"),
            execution: ToastStackExecution.Background,
            decide: (snapshot, token) =>
            {
                started.TrySetResult();
                release.Task.WaitAsync(timeout, token).GetAwaiter().GetResult();
                return new([snapshot.Items.Single().Id], []);
            },
            defaultDuration: policyDuration);

        // Act
        _ = fixture.Session.Toasts.ShowAsync("review");
        try
        {
            await started.Task.WaitAsync(timeout);
            _ = fixture.Session.Toasts.ShowAsync("ordinary");
            Dispatcher.UIThread.RunJobs();
            fixture.Clock.Advance(TimeSpan.FromSeconds(2));

            // Assert
            fixture.Host.Toasts.Should().ContainSingle().Which.Content.Should().Be("ordinary");
            fixture.Clock.Timers.Should().ContainSingle().Which.Delay.Should().Be(sessionDuration);
        }
        finally
        {
            release.TrySetResult();
        }

        await reviewVisible.Task.WaitAsync(timeout);
        fixture.Clock.Timers.Select(timer => timer.Delay).Should().Equal(sessionDuration, policyDuration);
    }

    [AvaloniaFact]
    public async Task PolicyDefaultDuration_ResumingVisibleToastKeepsRemainingTime()
    {
        // Arrange
        await using var fixture = new ToastTimingFixture(1, TimeSpan.FromSeconds(6));
        var policyDuration = TimeSpan.FromSeconds(12);
        var elapsed = TimeSpan.FromSeconds(3);
        var show = true;
        fixture.Host.ToastStackPolicy = ToastStackPolicies.Custom(
            decide: (snapshot, _) => new(show ? [snapshot.Items.Single().Id] : [], []),
            defaultDuration: policyDuration);
        _ = fixture.Session.Toasts.ShowAsync("review");
        Dispatcher.UIThread.RunJobs();
        var originalTimer = fixture.Clock.Timers.Should().ContainSingle().Which;
        fixture.Clock.Advance(elapsed);

        // Act
        show = false;
        fixture.Host.RefreshToastStackPolicy();
        show = true;
        fixture.Host.RefreshToastStackPolicy();

        // Assert
        originalTimer.IsDisposed.Should().BeTrue();
        fixture.Clock.Timers.Select(timer => timer.Delay).Should().Equal(policyDuration, policyDuration - elapsed);
    }

    [AvaloniaFact]
    public async Task PolicyDefaultDuration_PendingToastUsesPolicyAtFirstDisplay()
    {
        // Arrange
        await using var fixture = new ToastTimingFixture(0, TimeSpan.FromSeconds(6));
        var originalDuration = TimeSpan.FromSeconds(12);
        var newDuration = TimeSpan.FromSeconds(8);
        fixture.Host.ToastStackPolicy = ToastStackPolicies.Custom(
            decide: static (snapshot, _) => new([snapshot.Items.Single().Id], []),
            defaultDuration: originalDuration);
        _ = fixture.Session.Toasts.ShowAsync("review");
        Dispatcher.UIThread.RunJobs();

        // Act
        fixture.Host.ToastStackPolicy = ToastStackPolicies.Custom(
            decide: static (snapshot, _) => new([snapshot.Items.Single().Id], []),
            defaultDuration: newDuration);
        fixture.Host.MaxVisibleToasts = 1;

        // Assert
        fixture.Clock.Timers.Should().ContainSingle().Which.Delay.Should().Be(newDuration);
    }

    [AvaloniaTheory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(2147483648)]
    public void PolicyDefaultDuration_RejectsInvalidConfiguration(long milliseconds)
    {
        // Arrange
        var defaultDuration = TimeSpan.FromMilliseconds(milliseconds);

        // Act
        Action configure = () => _ = ToastStackPolicies.Custom(
            decide: static (_, _) => new([], []), defaultDuration: defaultDuration);

        // Assert
        configure.Should().Throw<ArgumentOutOfRangeException>().WithParameterName(nameof(defaultDuration));
    }
}

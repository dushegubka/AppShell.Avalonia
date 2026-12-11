namespace AppShell.Avalonia.Tests.Overlays;

using System.Collections.Specialized;
using AwesomeAssertions;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Themes.Fluent;
using global::Avalonia.Threading;
using global::AppShell.Avalonia.Navigation;
using global::AppShell.Avalonia.Overlays;

public sealed class ToastTimingTests
{
    [AvaloniaFact]
    public async Task Update_KeepsTheSameToastAndChangesItsRemainingDuration()
    {
        await using var fixture = new Fixture(1);
        var key = new ToastKey("export");
        var shown = fixture.Session.Toasts.Show(key, "saving");
        Dispatcher.UIThread.RunJobs();
        var before = fixture.Host.Toasts.Should().ContainSingle().Which;
        var duration = TimeSpan.FromSeconds(15);

        (await fixture.Session.Toasts.UpdateAsync(key, "saving", duration, progress: 0.6)).Should().BeTrue();
        before.HasProgress.Should().BeTrue();
        before.Progress.Should().Be(0.6);
        (await fixture.Session.Toasts.UpdateAsync(key, "saved")).Should().BeTrue();

        fixture.Host.Toasts.Should().ContainSingle().Which.Should().BeSameAs(before);
        before.Content.Should().Be("saved");
        before.HasProgress.Should().BeFalse();
        shown.IsCompleted.Should().BeFalse();
        fixture.Clock.Timers.Last().Delay.Should().Be(duration);
    }

    [AvaloniaTheory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public async Task TextToast_UsesSessionDefaultDuration(bool keyed, bool positioned)
    {
        // Arrange
        var duration = TimeSpan.FromSeconds(9);
        await using var fixture = new Fixture(1, duration);
        var key = new ToastKey("notice");
        var position = new Point(20, 40);
        var toasts = fixture.Session.Toasts;

        // Act
        _ = (keyed, positioned) switch
        {
            (false, false) => toasts.Show("message"),
            (false, true) => toasts.ShowAt("message", position),
            (true, false) => toasts.Show(key, "message"),
            (true, true) => toasts.ShowAt(key, "message", position)
        };
        Dispatcher.UIThread.RunJobs();

        // Assert
        fixture.Clock.Timers.Should().ContainSingle().Which.Delay.Should().Be(duration);
    }

    [AvaloniaFact]
    public async Task TextToast_ConfiguredDefaultDoesNotChangeOtherSessions()
    {
        // Arrange
        var customDuration = TimeSpan.FromSeconds(9);
        await using var custom = new Fixture(1, customDuration);
        await using var standard = new Fixture(1);

        // Act
        _ = custom.Session.Toasts.Show("custom");
        _ = standard.Session.Toasts.Show("standard");
        Dispatcher.UIThread.RunJobs();

        // Assert
        custom.Clock.Timers.Should().ContainSingle().Which.Delay.Should().Be(customDuration);
        standard.Clock.Timers.Should().ContainSingle().Which.Delay.Should().Be(TimeSpan.FromSeconds(4));
    }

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
        await using var fixture = new Fixture(2, sessionDuration);
        fixture.Host.ToastStackPolicy = ToastStackPolicies.Create(
            appliesTo: static toast => Equals(toast.Content, "review"),
            decide: static (snapshot, _) => new([snapshot.Items.Single().Id], []),
            defaultDuration: policyDuration);

        // Act
        var toasts = fixture.Session.Toasts;
        var key = new ToastKey("notice");
        var position = new Point(20, 40);
        _ = toasts.Show("ordinary");
        _ = (keyed, positioned) switch
        {
            (false, false) => toasts.Show("review"),
            (false, true) => toasts.ShowAt("review", position),
            (true, false) => toasts.Show(key, "review"),
            (true, true) => toasts.ShowAt(key, "review", position)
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
        await using var fixture = new Fixture(1, sessionDuration);
        Func<ToastStackSnapshot, CancellationToken, ToastStackPlan> decide =
            static (snapshot, _) => new([snapshot.Items.Single().Id], []);
        fixture.Host.ToastStackPolicy = ToastStackPolicies.Create(decide, default);

        // Act
        _ = fixture.Session.Toasts.Show("review");
        Dispatcher.UIThread.RunJobs();

        // Assert
        fixture.Clock.Timers.Should().ContainSingle().Which.Delay.Should().Be(sessionDuration);
    }

    [AvaloniaFact]
    public async Task PolicyDefaultDuration_ExplicitDurationStillHasPriority()
    {
        // Arrange
        await using var fixture = new Fixture(1, TimeSpan.FromSeconds(6));
        fixture.Host.ToastStackPolicy = ToastStackPolicies.Create(
            decide: static (snapshot, _) => new([snapshot.Items.Single().Id], []),
            defaultDuration: TimeSpan.FromSeconds(12));
        var explicitDuration = TimeSpan.FromSeconds(3);

        // Act
        _ = fixture.Session.Toasts.Show("review", duration: explicitDuration);
        Dispatcher.UIThread.RunJobs();

        // Assert
        fixture.Clock.Timers.Should().ContainSingle().Which.Delay.Should().Be(explicitDuration);
    }

    [AvaloniaFact]
    public async Task PolicyDefaultDuration_DoesNotExpireInteractiveToastsWithoutExplicitDuration()
    {
        // Arrange
        await using var fixture = new Fixture(1);
        fixture.Host.ToastStackPolicy = ToastStackPolicies.Create(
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
        await using var fixture = new Fixture(2, sessionDuration);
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
        fixture.Host.ToastStackPolicy = ToastStackPolicies.Create(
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
        _ = fixture.Session.Toasts.Show("review");
        try
        {
            await started.Task.WaitAsync(timeout);
            _ = fixture.Session.Toasts.Show("ordinary");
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
        await using var fixture = new Fixture(1, TimeSpan.FromSeconds(6));
        var policyDuration = TimeSpan.FromSeconds(12);
        var elapsed = TimeSpan.FromSeconds(3);
        var show = true;
        fixture.Host.ToastStackPolicy = ToastStackPolicies.Create(
            decide: (snapshot, _) => new(show ? [snapshot.Items.Single().Id] : [], []),
            defaultDuration: policyDuration);
        _ = fixture.Session.Toasts.Show("review");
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
        await using var fixture = new Fixture(0, TimeSpan.FromSeconds(6));
        var originalDuration = TimeSpan.FromSeconds(12);
        var newDuration = TimeSpan.FromSeconds(8);
        fixture.Host.ToastStackPolicy = ToastStackPolicies.Create(
            decide: static (snapshot, _) => new([snapshot.Items.Single().Id], []),
            defaultDuration: originalDuration);
        _ = fixture.Session.Toasts.Show("review");
        Dispatcher.UIThread.RunJobs();

        // Act
        fixture.Host.ToastStackPolicy = ToastStackPolicies.Create(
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
        Action configure = () => _ = ToastStackPolicies.Create(
            decide: static (_, _) => new([], []), defaultDuration: defaultDuration);

        // Assert
        configure.Should().Throw<ArgumentOutOfRangeException>().WithParameterName(nameof(defaultDuration));
    }

    [AvaloniaTheory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(2147483648)]
    public void Session_InvalidDefaultDurationFailsDuringConfiguration(long milliseconds)
    {
        // Arrange
        var duration = TimeSpan.FromMilliseconds(milliseconds);

        // Act
        Action configure = () => _ = new AppShellSession { DefaultToastDuration = duration };

        // Assert
        configure.Should().Throw<ArgumentOutOfRangeException>();
    }

    [AvaloniaFact]
    public async Task TextToast_ExplicitDurationOverridesSessionDefault()
    {
        // Arrange
        await using var fixture = new Fixture(1, TimeSpan.FromSeconds(9));
        var duration = TimeSpan.FromSeconds(2);

        // Act
        _ = fixture.Session.Toasts.Show("message", duration: duration);
        Dispatcher.UIThread.RunJobs();

        // Assert
        fixture.Clock.Timers.Should().ContainSingle().Which.Delay.Should().Be(duration);
    }

    [AvaloniaFact]
    public async Task InteractiveToast_WithoutDurationDoesNotStartDefaultTimer()
    {
        // Arrange
        await using var fixture = new Fixture(1, TimeSpan.FromSeconds(9));

        // Act
        var toast = fixture.Session.Toasts.ShowAsync<string, bool>("input", static context => context.Input);
        Dispatcher.UIThread.RunJobs();

        // Assert
        fixture.Host.Toasts.Should().ContainSingle().Which.Content.Should().Be("input");
        fixture.Clock.Timers.Should().BeEmpty();
        toast.IsCompleted.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task ReplacingToast_RestartsTimeoutUsingSessionClock()
    {
        var clock = new ManualClock();
        await using var session = new AppShellSession(clock);
        var host = new AppShellOverlayHost { Session = session };
        var window = new Window { Width = 480, Height = 400, Content = host };
        window.Styles.Add(new FluentTheme());
        window.Show();
        try
        {
            var key = new ToastKey("export");
            var duration = TimeSpan.FromSeconds(4);
            var original = session.Toasts.Show(key, "25%", duration);
            Dispatcher.UIThread.RunJobs();
            var originalTimer = Assert.Single(clock.Timers);
            Assert.Equal(duration, originalTimer.Delay);

            var replacement = session.Toasts.Show(key, "50%", duration);
            Assert.Equal(OverlayDismissal.Replaced, await original.WaitAsync(TimeSpan.FromSeconds(5)));
            var replacementTimer = Assert.Single(clock.Timers.Skip(1));
            Assert.Equal(duration, replacementTimer.Delay);
            Assert.True(originalTimer.IsDisposed);
            Assert.False(replacement.IsCompleted);
            Assert.Equal("50%", Assert.Single(host.Toasts).Content);

            originalTimer.InvokeCallback();
            Assert.False(replacement.IsCompleted);

            replacementTimer.InvokeCallback();
            Assert.Equal(OverlayDismissal.TimedOut, await replacement.WaitAsync(TimeSpan.FromSeconds(5)));
            Assert.Empty(host.Toasts);
            Assert.True(replacementTimer.IsDisposed);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public async Task MaximumVisibleToasts_QueuesAllPlacementsAndStartsEachTimerOnShow()
    {
        // Arrange
        await using var fixture = new Fixture(1);
        var duration = TimeSpan.FromSeconds(4);
        var first = fixture.Session.Toasts.Show("first", duration);
        var second = fixture.Session.Toasts.ShowAt("second", new Point(24, 64), duration);
        var third = fixture.Session.Toasts.Show("third", duration);
        Dispatcher.UIThread.RunJobs();

        // Assert
        fixture.Host.Toasts.Should().ContainSingle().Which.Content.Should().Be("first");
        fixture.Host.PositionedToasts.Should().BeEmpty();
        fixture.Clock.Timers.Should().ContainSingle();
        second.IsCompleted.Should().BeFalse();
        third.IsCompleted.Should().BeFalse();

        // Act
        fixture.Clock.Timers[0].InvokeCallback();

        // Assert
        (await first.WaitAsync(TimeSpan.FromSeconds(5))).Should().Be(OverlayDismissal.TimedOut);
        fixture.Host.Toasts.Should().ContainSingle().Which.Content.Should().Be("second");
        fixture.Host.PositionedToasts.Should().ContainSingle();
        fixture.Clock.Timers.Should().HaveCount(2);
        fixture.Clock.Timers[1].Delay.Should().Be(duration);

        // Act
        fixture.Host.Toasts[0].DismissCommand.Execute(null);

        // Assert
        (await second.WaitAsync(TimeSpan.FromSeconds(5))).Should().Be(OverlayDismissal.Dismissed);
        fixture.Host.Toasts.Should().ContainSingle().Which.Content.Should().Be("third");
        fixture.Clock.Timers.Should().HaveCount(3);
    }

    [AvaloniaFact]
    public async Task ReplacingQueuedKeyedToast_PreservesItsPlaceInQueue()
    {
        // Arrange
        await using var fixture = new Fixture(1);
        var key = new ToastKey("export");
        _ = fixture.Session.Toasts.Show("active");
        var old = fixture.Session.Toasts.Show(key, "old");
        _ = fixture.Session.Toasts.Show("later");
        Dispatcher.UIThread.RunJobs();

        // Act
        var replacement = fixture.Session.Toasts.ShowAt(key, "replacement", new Point(20, 40));

        // Assert
        (await old.WaitAsync(TimeSpan.FromSeconds(5))).Should().Be(OverlayDismissal.Replaced);
        fixture.Host.Toasts.Should().ContainSingle().Which.Content.Should().Be("active");
        fixture.Clock.Timers.Should().ContainSingle();

        // Act
        fixture.Host.Toasts[0].DismissCommand.Execute(null);

        // Assert
        fixture.Host.Toasts.Should().ContainSingle().Which.Content.Should().Be("replacement");
        fixture.Host.PositionedToasts.Should().ContainSingle();
        replacement.IsCompleted.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task ReducingLimit_PausesVisibleTimeAndResumesItWhenThereIsRoom()
    {
        // Arrange
        await using var fixture = new Fixture(2);
        var duration = TimeSpan.FromSeconds(10);
        _ = fixture.Session.Toasts.Show("first", duration);
        var second = fixture.Session.Toasts.Show("second", duration);
        Dispatcher.UIThread.RunJobs();
        var originalTimer = fixture.Clock.Timers[1];
        fixture.Clock.Advance(TimeSpan.FromSeconds(3));

        // Act
        fixture.Host.MaxVisibleToasts = 1;

        // Assert
        fixture.Host.Toasts.Should().ContainSingle().Which.Content.Should().Be("first");
        originalTimer.IsDisposed.Should().BeTrue();
        second.IsCompleted.Should().BeFalse();

        // Act
        fixture.Clock.Advance(TimeSpan.FromSeconds(30));
        originalTimer.InvokeCallback();
        Dispatcher.UIThread.RunJobs();
        fixture.Host.MaxVisibleToasts = 2;

        // Assert
        fixture.Host.Toasts.Select(toast => toast.Content).Should().Equal("first", "second");
        fixture.Clock.Timers.Should().HaveCount(3);
        fixture.Clock.Timers[2].Delay.Should().Be(TimeSpan.FromSeconds(7));
        second.IsCompleted.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task QueuedToast_CanCancelAndRemainingQueueClosesWithHost()
    {
        // Arrange
        await using var fixture = new Fixture(1);
        fixture.Host.MaxVisibleInteractiveToasts = 0;
        using var cancellation = new CancellationTokenSource();
        var active = fixture.Session.Toasts.Show("active");
        var cancelled = fixture.Session.Toasts.Show("cancelled", cancellationToken: cancellation.Token);
        var queued = fixture.Session.Toasts.ShowAsync<int, string>(3, static context => context.Input);
        Dispatcher.UIThread.RunJobs();

        // Act
        cancellation.Cancel();

        // Assert
        (await cancelled.WaitAsync(TimeSpan.FromSeconds(5))).Should().Be(OverlayDismissal.Cancelled);
        fixture.Host.Toasts.Should().ContainSingle().Which.Content.Should().Be("active");
        fixture.Session.Navigation.CanGoBack.Should().BeFalse();

        // Act
        fixture.Window.Close();

        // Assert
        (await active.WaitAsync(TimeSpan.FromSeconds(5))).Should().Be(OverlayDismissal.HostClosed);
        (await queued.WaitAsync(TimeSpan.FromSeconds(5))).Should().Be(new OverlayResult<string>.Closed(OverlayDismissal.HostClosed));
        fixture.Host.Toasts.Should().BeEmpty();
        fixture.Clock.Timers.Should().ContainSingle();
    }

    [AvaloniaFact]
    public async Task ReducingLimit_AfterVisibleTimeExpired_CompletesQueuedTimer()
    {
        // Arrange
        await using var fixture = new Fixture(1);
        var duration = TimeSpan.FromSeconds(4);
        var toast = fixture.Session.Toasts.Show("expired", duration);
        Dispatcher.UIThread.RunJobs();
        fixture.Clock.Advance(duration);
        fixture.Clock.Timers[0].InvokeCallback();

        // Act
        fixture.Host.MaxVisibleToasts = 0;

        // Assert
        (await toast.WaitAsync(TimeSpan.FromSeconds(5))).Should().Be(OverlayDismissal.TimedOut);
        fixture.Host.Toasts.Should().BeEmpty();
    }

    [AvaloniaFact]
    public async Task InteractiveQuota_LeavesRoomForOrdinaryToastsAndPreservesInteractiveOrder()
    {
        // Arrange
        await using var fixture = new Fixture(3);
        fixture.Host.MaxVisibleInteractiveToasts = 1;

        // Act
        var firstInput = fixture.Session.Toasts.ShowAsync<string, bool>("first input", static context => context.Input);
        var secondInput = fixture.Session.Toasts.ShowAtAsync<string, bool>(new Point(24, 64),
            "second input", static context => context.Input);
        _ = fixture.Session.Toasts.Show("first notification");
        _ = fixture.Session.Toasts.Show("second notification");
        _ = fixture.Session.Toasts.Show("third notification");
        Dispatcher.UIThread.RunJobs();

        // Assert
        fixture.Host.Toasts.Select(toast => toast.Content).Should()
            .Equal("first input", "first notification", "second notification");
        fixture.Host.PositionedToasts.Should().BeEmpty();
        secondInput.IsCompleted.Should().BeFalse();

        // Act
        await fixture.Session.Navigation.GoBackAsync();

        // Assert
        (await firstInput.WaitAsync(TimeSpan.FromSeconds(5))).Should()
            .Be(new OverlayResult<bool>.Closed(OverlayDismissal.Dismissed));
        fixture.Host.Toasts.Select(toast => toast.Content).Should()
            .Equal("first notification", "second notification", "second input");
        fixture.Host.PositionedToasts.Should().ContainSingle();
        secondInput.IsCompleted.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task ChangingInteractiveQuota_RequeuesOnlyInteractiveToastsAndPreservesTheirOrder()
    {
        // Arrange
        await using var fixture = new Fixture(3);
        var first = fixture.Session.Toasts.ShowAsync<string, bool>("first input", static context => context.Input);
        var second = fixture.Session.Toasts.ShowAsync<string, bool>("second input", static context => context.Input);
        _ = fixture.Session.Toasts.Show("visible notification");
        _ = fixture.Session.Toasts.Show("waiting notification");
        Dispatcher.UIThread.RunJobs();

        // Act
        fixture.Host.MaxVisibleInteractiveToasts = 0;

        // Assert
        fixture.Host.Toasts.Select(toast => toast.Content).Should().Equal("visible notification", "waiting notification");
        first.IsCompleted.Should().BeFalse();
        second.IsCompleted.Should().BeFalse();
        fixture.Session.Navigation.CanGoBack.Should().BeFalse();

        // Act
        fixture.Host.MaxVisibleInteractiveToasts = 1;

        // Assert
        fixture.Host.Toasts.Select(toast => toast.Content).Should()
            .Equal("visible notification", "waiting notification", "first input");

        // Act
        fixture.Host.MaxVisibleInteractiveToasts = null;

        // Assert
        fixture.Host.Toasts.Select(toast => toast.Content).Should()
            .Equal("visible notification", "first input", "second input");

        // Act
        fixture.Host.Toasts[0].DismissCommand.Execute(null);

        // Assert
        fixture.Host.Toasts.Select(toast => toast.Content).Should()
            .Equal("first input", "second input", "waiting notification");
    }

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task FullStack_OrdinaryToastAllocationsDoNotGrowWithBacklog(bool useFifoPolicy)
    {
        // Arrange
        await using var fixture = new Fixture(2);
        if (useFifoPolicy)
        {
            fixture.Host.ToastStackPolicy = ToastStackPolicies.Fifo;
        }

        _ = fixture.Session.Toasts.Show("first notification");
        _ = fixture.Session.Toasts.Show("second notification");
        Dispatcher.UIThread.RunJobs();
        _ = MeasureQueuedToastBurst(fixture);
        var shortQueueBytes = MeasureQueuedToastBurst(fixture);

        for (var index = 0; index < 64; index++)
        {
            _ = fixture.Session.Toasts.Show("queued notification");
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

    private static long MeasureQueuedToastBurst(Fixture fixture)
    {
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var index = 0; index < 5; index++)
        {
            _ = fixture.Session.Toasts.Show("queued notification");
        }

        Dispatcher.UIThread.RunJobs();
        return GC.GetAllocatedBytesForCurrentThread() - before;
    }

    [AvaloniaFact]
    public async Task InteractiveToast_PreemptsNewestOrdinaryToastAndPreservesItsRemainingTime()
    {
        // Arrange
        await using var fixture = new Fixture(2);
        fixture.Host.MaxVisibleInteractiveToasts = 1;
        var duration = TimeSpan.FromSeconds(10);
        _ = fixture.Session.Toasts.Show("first notification", duration);
        var displaced = fixture.Session.Toasts.Show("second notification", duration);
        _ = fixture.Session.Toasts.Show("waiting notification", duration);
        Dispatcher.UIThread.RunJobs();
        var originalTimer = fixture.Clock.Timers[1];
        fixture.Clock.Advance(TimeSpan.FromSeconds(3));

        // Act
        string[]? visibleOnNextJob = null;
        var input = fixture.Session.Toasts.ShowAsync<string, bool>("input", context =>
        {
            Dispatcher.UIThread.Post(() =>
            {
                visibleOnNextJob = fixture.Host.Toasts.Select(toast => (string)toast.Content).ToArray();
            }, DispatcherPriority.Send);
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
        await using var fixture = new Fixture(1);
        fixture.Host.ToastStackPolicy = ToastStackPolicies.Fifo;
        var notification = fixture.Session.Toasts.Show("notification");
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
        await using var fixture = new Fixture(1);
        fixture.Host.ToastStackPolicy = ToastStackPolicies.Fifo;
        _ = fixture.Session.Toasts.Show("first notification");
        _ = fixture.Session.Toasts.ShowAsync<string, bool>("waiting input", static context => context.Input);
        Dispatcher.UIThread.RunJobs();

        // Act
        object? visibleOnNextJob = null;
        fixture.Host.ToastStackPolicy = ToastStackPolicies.Create(toasts =>
        {
            _ = fixture.Session.Toasts.Show("second notification");
            Dispatcher.UIThread.Post(() =>
            {
                visibleOnNextJob = fixture.Host.Toasts.Single().Content;
            });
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
        await using var fixture = new Fixture(1);
        fixture.Host.ToastStackPolicy = ToastStackPolicies.Create(
            static toasts => toasts.OrderByDescending(static toast => toast.ArrivalOrder),
            static (_, _) => true);
        var first = fixture.Session.Toasts.Show("first notification");
        Dispatcher.UIThread.RunJobs();

        // Act
        _ = fixture.Session.Toasts.Show("second notification");
        Dispatcher.UIThread.RunJobs();

        // Assert
        fixture.Host.Toasts.Should().ContainSingle().Which.Content.Should().Be("second notification");
        first.IsCompleted.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task CustomPolicy_ControlsPriorityAndWhetherToastsCanBeDisplaced()
    {
        // Arrange
        await using var fixture = new Fixture(1);
        fixture.Host.ToastStackPolicy = new NotificationsFirstPolicy(allowPreemption: false);
        var input = fixture.Session.Toasts.ShowAsync<string, bool>("input", static context => context.Input);
        _ = fixture.Session.Toasts.Show("notification");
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
        await using var fixture = new Fixture(0);
        fixture.Host.ToastStackPolicy = new NotificationsFirstPolicy(allowPreemption: true);
        _ = fixture.Session.Toasts.ShowAsync<string, bool>("first", static context => context.Input);
        _ = fixture.Session.Toasts.Show("second");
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
        await using var fixture = new Fixture(2);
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

    [AvaloniaFact]
    public async Task PolicyChangeDuringPriorityEvaluation_ReevaluatesWithoutRemovingTheToastTwice()
    {
        // Arrange
        await using var fixture = new Fixture(0);
        _ = fixture.Session.Toasts.Show("waiting");
        Dispatcher.UIThread.RunJobs();
        fixture.Host.ToastStackPolicy = new CallbackPolicy(() => fixture.Host.ToastStackPolicy = ToastStackPolicies.Fifo);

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
        await using var fixture = new Fixture(0);
        _ = fixture.Session.Toasts.Show("waiting");
        Dispatcher.UIThread.RunJobs();
        var invalidPolicy = ToastStackPolicies.Create(static _ => []);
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
        await using var fixture = new Fixture(1);
        fixture.Host.ToastStackPolicy = ToastStackPolicies.Fifo;
        var visible = new PolicyNotice(0, false);
        var blocked = new PolicyNotice(3, false);
        var permitted = new PolicyNotice(2, true);
        _ = fixture.Session.Toasts.ShowAsync<PolicyNotice, bool>(visible, static context => context.Input);
        _ = fixture.Session.Toasts.ShowAsync<PolicyNotice, bool>(blocked, static context => context.Input);
        _ = fixture.Session.Toasts.ShowAsync<PolicyNotice, bool>(permitted, static context => context.Input);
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
        await using var fixture = new Fixture(1);
        fixture.Host.ToastStackPolicy = new PositionPriorityPolicy();
        var key = new ToastKey("progress");
        var visible = fixture.Session.Toasts.ShowAt("visible", new Point(5, 0));
        var pending = fixture.Session.Toasts.ShowAt(key, "pending", new Point(3, 0));
        Dispatcher.UIThread.RunJobs();

        // Act
        _ = fixture.Session.Toasts.ShowAt(key, "replacement", new Point(7, 0));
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
        await using var fixture = new Fixture(1);
        fixture.Host.ToastStackPolicy = new PositionPriorityPolicy();
        var key = new ToastKey("progress");
        var visible = fixture.Session.Toasts.ShowAt(key, "visible", new Point(7, 0));
        _ = fixture.Session.Toasts.ShowAt("pending", new Point(5, 0));
        Dispatcher.UIThread.RunJobs();

        // Act
        var replacement = fixture.Session.Toasts.ShowAt(key, "replacement", new Point(3, 0));
        Dispatcher.UIThread.RunJobs();

        // Assert
        (await visible.WaitAsync(TimeSpan.FromSeconds(5))).Should().Be(OverlayDismissal.Replaced);
        fixture.Host.Toasts.Should().ContainSingle().Which.Content.Should().Be("pending");
        replacement.IsCompleted.Should().BeFalse();
    }

    private sealed record PolicyNotice(int Priority, bool MayPreempt);

    private sealed class NoticePriorityPolicy : IToastStackPolicy
    {
        public IEnumerable<ToastStackItem> Order(IReadOnlyList<ToastStackItem> toasts) =>
            toasts.OrderByDescending(toast => toast.Content is PolicyNotice notice ? notice.Priority : 0)
                .ThenBy(toast => toast.ArrivalOrder);

        public bool CanPreempt(ToastStackItem incoming, ToastStackItem visible) =>
            incoming.Content is PolicyNotice { MayPreempt: true };
    }

    private sealed class PositionPriorityPolicy : IToastStackPolicy
    {
        public IEnumerable<ToastStackItem> Order(IReadOnlyList<ToastStackItem> toasts) =>
            toasts.OrderByDescending(toast => toast.Position?.X ?? 0).ThenBy(toast => toast.ArrivalOrder);

        public bool CanPreempt(ToastStackItem incoming, ToastStackItem visible) => !visible.IsInteractive;
    }

    private sealed record PriorityForm(int Priority);

    private sealed class FormPriorityPolicy : IToastStackPolicy
    {
        public IEnumerable<ToastStackItem> Order(IReadOnlyList<ToastStackItem> toasts) =>
            toasts.OrderByDescending(toast => toast.Content is PriorityForm form ? form.Priority : 0)
                .ThenBy(toast => toast.ArrivalOrder);

        public bool CanPreempt(ToastStackItem incoming, ToastStackItem visible) => true;
    }

    private sealed class CallbackPolicy : IToastStackPolicy
    {
        private readonly Action _onPriority;

        public CallbackPolicy(Action onPriority)
        {
            _onPriority = onPriority;
        }

        public IEnumerable<ToastStackItem> Order(IReadOnlyList<ToastStackItem> toasts)
        {
            _onPriority();
            return toasts.OrderBy(toast => toast.ArrivalOrder);
        }

        public bool CanPreempt(ToastStackItem incoming, ToastStackItem visible) => false;
    }

    private sealed class NotificationsFirstPolicy : IToastStackPolicy
    {
        private readonly bool _allowPreemption;

        public NotificationsFirstPolicy(bool allowPreemption)
        {
            _allowPreemption = allowPreemption;
        }

        public IEnumerable<ToastStackItem> Order(IReadOnlyList<ToastStackItem> toasts) =>
            toasts.OrderBy(toast => toast.IsInteractive).ThenBy(toast => toast.ArrivalOrder);

        public bool CanPreempt(ToastStackItem incoming, ToastStackItem visible) => _allowPreemption;
    }

    [AvaloniaFact]
    public async Task PolicyOrder_DeterminesAdmissionAndTrimming()
    {
        // Arrange
        await using var fixture = new Fixture(0);
        fixture.Host.ToastStackPolicy = ToastStackPolicies.Create(
            static toasts => toasts.OrderByDescending(toast => toast.ArrivalOrder));
        _ = fixture.Session.Toasts.Show("first");
        _ = fixture.Session.Toasts.Show("second");
        _ = fixture.Session.Toasts.Show("third");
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
        await using var fixture = new Fixture(2);
        fixture.Host.ToastStackPolicy = ToastStackPolicies.Create(NewestInputFirst,
            static (incoming, visible) => incoming.IsInteractive && !visible.IsInteractive);
        var first = fixture.Session.Toasts.Show("older");
        _ = fixture.Session.Toasts.Show("newer");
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
        await using var fixture = new Fixture(0);
        fixture.Host.MaxVisibleInteractiveToasts = 1;
        fixture.Host.ToastStackPolicy = ToastStackPolicies.Create(NewestInputFirst);
        _ = fixture.Session.Toasts.ShowAsync<string, bool>("older input", static context => context.Input);
        _ = fixture.Session.Toasts.Show("notification");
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
        await using var fixture = new Fixture(1);
        var originalPolicy = fixture.Host.ToastStackPolicy;
        var visible = fixture.Session.Toasts.Show("visible");
        _ = fixture.Session.Toasts.Show("waiting");
        Dispatcher.UIThread.RunJobs();

        // Act
        Action setPolicy = () => fixture.Host.ToastStackPolicy = ToastStackPolicies.Create(
            toasts => duplicate ? toasts.Append(toasts[0]) : toasts.Skip(1));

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

    private static IEnumerable<ToastStackItem> NewestInputFirst(IReadOnlyList<ToastStackItem> toasts) =>
        toasts.OrderByDescending(toast => toast.IsInteractive).ThenByDescending(toast => toast.ArrivalOrder);

    private sealed class Fixture : IAsyncDisposable
    {
        public Fixture(int limit, TimeSpan? defaultToastDuration = null)
        {
            Session = defaultToastDuration is { } duration
                ? new AppShellSession(Clock) { DefaultToastDuration = duration }
                : new AppShellSession(Clock);
            Host = new AppShellOverlayHost { Session = Session, MaxVisibleToasts = limit };
            Window = new Window { Width = 480, Height = 400, Content = Host };
            Window.Styles.Add(new FluentTheme());
            Window.Show();
        }

        public ManualClock Clock { get; } = new();
        public AppShellSession Session { get; }
        public AppShellOverlayHost Host { get; }
        public Window Window { get; }

        public async ValueTask DisposeAsync()
        {
            if (Window.IsVisible)
            {
                Window.Close();
            }

            await Session.DisposeAsync();
        }
    }

    private sealed class ManualClock : TimeProvider
    {
        private long _timestamp;

        public List<ManualTimer> Timers { get; } = [];
        public override long TimestampFrequency => TimeSpan.TicksPerSecond;

        public override long GetTimestamp() => _timestamp;

        public void Advance(TimeSpan elapsed) => _timestamp += elapsed.Ticks;

        public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
        {
            var timer = new ManualTimer(callback, state, dueTime);
            Timers.Add(timer);
            return timer;
        }
    }

    private sealed class ManualTimer : ITimer
    {
        private readonly TimerCallback _callback;
        private readonly object? _state;

        public ManualTimer(TimerCallback callback, object? state, TimeSpan delay)
        {
            _callback = callback;
            _state = state;
            Delay = delay;
        }

        public TimeSpan Delay { get; private set; }
        public bool IsDisposed { get; private set; }

        public bool Change(TimeSpan dueTime, TimeSpan period)
        {
            Delay = dueTime;
            return !IsDisposed;
        }

        public void InvokeCallback() => _callback(_state);

        public void Dispose() => IsDisposed = true;

        public ValueTask DisposeAsync()
        {
            Dispose();
            return ValueTask.CompletedTask;
        }
    }
}

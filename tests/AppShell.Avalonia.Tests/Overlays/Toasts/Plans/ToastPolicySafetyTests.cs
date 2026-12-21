namespace AppShell.Avalonia.Tests.Overlays.Toasts.Plans;

using AwesomeAssertions;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Threading;
using global::AppShell.Avalonia.Overlays.Results;
using global::AppShell.Avalonia.Overlays.Toasts;
using global::AppShell.Avalonia.Overlays.Toasts.Plans;
using global::AppShell.Avalonia.Overlays.Toasts.Stack;
using global::AppShell.Avalonia.Tests.Overlays.Toasts.Stack.Support;

public sealed class ToastPolicySafetyTests
{
    private static readonly TimeSpan _timeout = TimeSpan.FromSeconds(4);

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task PlanHidesExisting_ExcessNewRequestGetsQueueFull(bool interactive)
    {
        // Arrange
        await using var f = new ToastTimingFixture(1);
        f.Host.MaxPendingToasts = 1;
        f.Host.ToastStackPolicy = ToastStackPolicies.Custom(static (snapshot, _) =>
            new ToastStackPlan(snapshot.Items.Count == 1 ? [snapshot.Items[0].Id] : [], []));
        var first = f.Session.Toasts.ShowAsync("first");
        Dispatcher.UIThread.RunJobs();
        f.Host.Toasts.Should().ContainSingle();

        // Act
        var next = ShowNextAsync(f.Session.Toasts, interactive);
        Dispatcher.UIThread.RunJobs();

        // Assert
        (await next.WaitAsync(_timeout)).Should().Be(OverlayDismissal.QueueFull);
        first.IsCompleted.Should().BeFalse();
        f.Host.Toasts.Should().ContainSingle().Which.Content.Should().Be("first");
        f.Clock.Timers.Should().ContainSingle().Which.IsDisposed.Should().BeFalse();
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Switch_ThrowingPredicate_RestoresPreviousPolicyAndQueue(bool previousIsPlan)
    {
        // Arrange
        await using var f = new ToastTimingFixture(1);
        var admit = false;
        IToastStackPolicy previous = previousIsPlan
            ? ToastStackPolicies.Custom((snapshot, _) =>
                new ToastStackPlan(admit ? [snapshot.Items[0].Id] : [], []))
            : ToastStackPolicies.Fifo;
        f.Host.ToastStackPolicy = previous;
        var first = f.Session.Toasts.ShowAsync("deferred");
        Dispatcher.UIThread.RunJobs();
        var invalid = ToastStackPolicies.Custom(static (_, _) => new([], []),
            appliesTo: static _ => throw new FormatException());

        // Act
        Action change = () => f.Host.ToastStackPolicy = invalid;
        change.Should().Throw<FormatException>();
        admit = true;
        f.Host.RefreshToastStackPolicy();
        Dispatcher.UIThread.RunJobs();

        // Assert
        f.Host.ToastStackPolicy.Should().BeSameAs(previous);
        f.Host.Toasts.Should().ContainSingle().Which.Content.Should().Be("deferred");
        first.IsCompleted.Should().BeFalse();
    }

    [AvaloniaTheory]
    [InlineData(0L)]
    [InlineData(-1L)]
    [InlineData(2147483648L)]
    public async Task Switch_InvalidDurationFromCustomPolicy_RejectsBeforeActivation(long milliseconds)
    {
        // Arrange
        await using var f = new ToastTimingFixture(1);
        var host = f.Host;
        var previous = host.ToastStackPolicy;
        var policy = new CustomDurationPolicy { DefaultDuration = TimeSpan.FromMilliseconds(milliseconds) };

        // Act
        Action set = () => host.ToastStackPolicy = policy;

        // Assert
        set.Should().Throw<ArgumentOutOfRangeException>();
        host.ToastStackPolicy.Should().BeSameAs(previous);
        host.Toasts.Should().BeEmpty();
        f.Clock.Timers.Should().BeEmpty();
    }

    [AvaloniaFact]
    public async Task Show_ChangingPolicyGetterAfterActivation_CannotInstallUncheckedTimeout()
    {
        // Arrange
        await using var f = new ToastTimingFixture(1);
        var policy = new CustomDurationPolicy { DefaultDuration = TimeSpan.FromSeconds(8) };
        f.Host.ToastStackPolicy = policy;
        policy.DefaultDuration = TimeSpan.Zero;

        // Act
        var shown = f.Session.Toasts.ShowAsync("custom");
        Dispatcher.UIThread.RunJobs();

        // Assert
        f.Clock.Timers.Should().ContainSingle().Which.Delay.Should().Be(TimeSpan.FromSeconds(8));
        f.Clock.Timers[0].InvokeCallback();
        (await shown.WaitAsync(_timeout)).Should().Be(OverlayDismissal.TimedOut);
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task LowerLimit_TrimsNewestWaitingRequestsAcrossPolicies(bool planned)
    {
        // Arrange
        await using var f = new ToastTimingFixture(1);
        f.Host.MaxPendingToasts = 3;
        if (planned)
        {
            f.Host.ToastStackPolicy = ToastStackPolicies.Custom(static (s, _) =>
                new([s.Items[0].Id], []));
        }

        var visible = f.Session.Toasts.ShowAsync("visible");
        var first = f.Session.Toasts.ShowAsync("first");
        var last = f.Session.Toasts.ShowAsync("last");
        Dispatcher.UIThread.RunJobs();

        // Act
        f.Host.MaxPendingToasts = 1;
        Dispatcher.UIThread.RunJobs();

        // Assert
        (await last.WaitAsync(_timeout)).Should().Be(OverlayDismissal.QueueFull);
        first.IsCompleted.Should().BeFalse();
        visible.IsCompleted.Should().BeFalse();
        f.Host.Toasts.Should().ContainSingle().Which.Content.Should().Be("visible");
        f.Host.Toasts.Single().DismissCommand.Execute(null);
        Dispatcher.UIThread.RunJobs();
        f.Host.Toasts.Should().ContainSingle().Which.Content.Should().Be("first");
    }

    [AvaloniaFact]
    public async Task LowerVisibleLimit_DemotedToastsRespectSharedWaitingBudget()
    {
        // Arrange
        await using var f = new ToastTimingFixture(2);
        f.Host.MaxPendingToasts = 1;
        var first = f.Session.Toasts.ShowAsync("first");
        var last = f.Session.Toasts.ShowAsync<int, string>(3, static context => context.Input);
        Dispatcher.UIThread.RunJobs();

        // Act
        f.Host.MaxVisibleToasts = 0;
        Dispatcher.UIThread.RunJobs();

        // Assert
        (await last.WaitAsync(_timeout)).Should().Be(new OverlayResult<string>.Closed(OverlayDismissal.QueueFull));
        first.IsCompleted.Should().BeFalse();
        f.Host.MaxVisibleToasts = 1;
        Dispatcher.UIThread.RunJobs();
        f.Host.Toasts.Should().ContainSingle().Which.Content.Should().Be("first");
    }

    [AvaloniaFact]
    public async Task Refresh_HidesAllPreviouslyVisibleToasts_ReleasesExcessAndResumesSurvivor()
    {
        // Arrange
        await using var f = new ToastTimingFixture(2);
        f.Host.MaxPendingToasts = 1;
        var show = true;
        f.Host.ToastStackPolicy = ToastStackPolicies.Custom((s, _) =>
            new(show ? s.Items.Select(item => item.Id).ToArray() : [], []));
        var first = f.Session.Toasts.ShowAsync("first");
        var last = f.Session.Toasts.ShowAsync("last");
        Dispatcher.UIThread.RunJobs();

        // Act
        show = false;
        f.Host.RefreshToastStackPolicy();
        Dispatcher.UIThread.RunJobs();

        // Assert
        f.Host.Toasts.Should().BeEmpty();
        (await last.WaitAsync(_timeout)).Should().Be(OverlayDismissal.QueueFull);
        first.IsCompleted.Should().BeFalse();
        show = true;
        f.Host.RefreshToastStackPolicy();
        Dispatcher.UIThread.RunJobs();
        f.Host.Toasts.Should().ContainSingle().Which.Content.Should().Be("first");
    }

    private static async Task<OverlayDismissal> ShowNextAsync(IToastService toasts, bool interactive)
    {
        if (!interactive)
        {
            return await toasts.ShowAsync("next").WaitAsync(_timeout);
        }

        var result = await toasts.ShowAsync<int, string>(3, static context => context.Input).WaitAsync(_timeout);
        return result.Should().BeOfType<OverlayResult<string>.Closed>().Which.Reason;
    }
}

namespace AppShell.Avalonia.Tests.Overlays.Toasts.Stack;

using global::Avalonia.Headless.XUnit;
using global::Avalonia.Threading;
using AwesomeAssertions;
using global::AppShell.Avalonia.Overlays.Results;
using global::AppShell.Avalonia.Overlays.Toasts;
using global::AppShell.Avalonia.Overlays.Toasts.Stack;
using global::AppShell.Avalonia.Tests.Overlays.Toasts.Stack.Support;

public sealed class PendingToastLimitTests
{
    private static readonly TimeSpan _timeout = TimeSpan.FromSeconds(4);

    [AvaloniaFact]
    public async Task KeyedToast_PolicyChangesDuringAdmission_DoesNotLeaveAnOrphan()
    {
        // Arrange
        await using var fixture = new ToastTimingFixture(2);
        var host = fixture.Host;
        host.MaxPendingToasts = 0;
        host.ToastStackPolicy = ToastStackPolicies.Custom(
            (_, _) =>
            {
                host.MaxVisibleToasts = 1;
                host.ToastStackPolicy = ToastStackPolicies.Fifo;
                return new([], []);
            },
            appliesTo: static toast => Equals(toast.Content, "new"));
        var key = new ToastKey("item");
        var toasts = fixture.Session.Toasts;
        var first = toasts.ShowAsync(key, "old");
        Dispatcher.UIThread.RunJobs();

        // Act
        var second = toasts.ShowAsync(key, "new");
        Dispatcher.UIThread.RunJobs();

        // Assert
        (await second.WaitAsync(_timeout)).Should().Be(OverlayDismissal.QueueFull);
        first.IsCompleted.Should().BeFalse();
        (await toasts.UpdateAsync(key, "updated")).Should().BeTrue();
        host.MaxVisibleToasts = 2;
        Dispatcher.UIThread.RunJobs();
        host.Toasts.Single().Content.Should().Be("updated");
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task KeyedInlineToast_NoQueue_OnlyReplacesWhenAdmitted(bool originalInPlan)
    {
        // Arrange
        await using var fixture = new ToastTimingFixture(2);
        fixture.Host.MaxPendingToasts = 0;
        fixture.Host.ToastStackPolicy = ToastStackPolicies.Custom(
            static (snapshot, _) => new(snapshot.Items.Where(item => !Equals(item.PolicyData, "wait"))
                .Select(item => item.Id).ToArray(), []),
            appliesTo: toast => originalInPlan || !Equals(toast.Content, "old"),
            selectData: static toast => toast.Content);
        var key = new ToastKey("item");
        var toasts = fixture.Session.Toasts;
        var first = toasts.ShowAsync(key, "old");
        Dispatcher.UIThread.RunJobs();

        // Act
        var waiting = toasts.ShowAsync(key, "wait");
        Dispatcher.UIThread.RunJobs();

        // Assert
        first.IsCompleted.Should().BeFalse();
        (await waiting.WaitAsync(_timeout)).Should().Be(OverlayDismissal.QueueFull);
        fixture.Host.Toasts.Single().Content.Should().Be("old");
        var accepted = toasts.ShowAsync(key, "ready");
        Dispatcher.UIThread.RunJobs();
        (await first.WaitAsync(_timeout)).Should().Be(OverlayDismissal.Replaced);
        accepted.IsCompleted.Should().BeFalse();
        fixture.Host.Toasts.Single().Content.Should().Be("ready");
    }

    [AvaloniaFact]
    public async Task Queue_Full_RejectsBeforeCallingApplicationPolicy()
    {
        // Arrange
        await using var fixture = new ToastTimingFixture(0);
        fixture.Host.MaxPendingToasts = 1;
        var calls = 0;
        fixture.Host.ToastStackPolicy = ToastStackPolicies.Custom(
            static (_, _) => new([], []),
            appliesTo: _ =>
            {
                calls++;
                return true;
            });
        var first = fixture.Session.Toasts.ShowAsync("first");
        Dispatcher.UIThread.RunJobs();

        // Act
        var next = fixture.Session.Toasts.ShowAsync("excess");
        Dispatcher.UIThread.RunJobs();

        // Assert
        (await next.WaitAsync(_timeout)).Should().Be(OverlayDismissal.QueueFull);
        first.IsCompleted.Should().BeFalse();
        calls.Should().Be(1);
    }

    [AvaloniaFact]
    public async Task KeyedBackgroundToast_NoQueue_RejectsBeforeReplacingTheVisibleMessage()
    {
        // Arrange
        await using var fixture = new ToastTimingFixture(2);
        fixture.Host.MaxPendingToasts = 0;
        fixture.Host.ToastStackPolicy = ToastStackPolicies.Custom(
            static (_, _) => new([], []),
            appliesTo: static toast => Equals(toast.Content, "new"),
            execution: global::AppShell.Avalonia.Overlays.Toasts.Plans.ToastStackExecution.Background);
        var key = new ToastKey("item");
        var toasts = fixture.Session.Toasts;
        var first = toasts.ShowAsync(key, "old");
        Dispatcher.UIThread.RunJobs();

        // Act
        var second = toasts.ShowAsync(key, "new");
        Dispatcher.UIThread.RunJobs();

        // Assert
        first.IsCompleted.Should().BeFalse();
        (await second.WaitAsync(_timeout)).Should().Be(OverlayDismissal.QueueFull);
        fixture.Host.Toasts.Single().Content.Should().Be("old");
        (await toasts.UpdateAsync(key, "updated")).Should().BeTrue();
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Queue_Full_RejectsEvenInteractiveWithoutDisplacingExisting(bool planned)
    {
        // Arrange
        await using var fixture = new ToastTimingFixture(1);
        fixture.Host.MaxPendingToasts = 1;
        if (planned)
        {
            fixture.Host.ToastStackPolicy = ToastStackPolicies.Custom((snapshot, _) =>
                new(snapshot.Items.Take(1).Select(item => item.Id).ToArray(), []));
        }

        var toasts = fixture.Session.Toasts;
        var first = toasts.ShowAsync("first");
        var second = toasts.ShowAsync("second");
        Dispatcher.UIThread.RunJobs();

        // Act
        var ordinary = toasts.ShowAsync("third");
        var interactive = toasts.ShowAsync<string, int>("input", context => context.Input);
        Dispatcher.UIThread.RunJobs();

        // Assert
        (await ordinary.WaitAsync(_timeout)).Should().Be(OverlayDismissal.QueueFull);
        (await interactive.WaitAsync(_timeout)).Should().BeOfType<OverlayResult<int>.Closed>()
            .Which.Reason.Should().Be(OverlayDismissal.QueueFull);
        first.IsCompleted.Should().BeFalse();
        second.IsCompleted.Should().BeFalse();
        fixture.Host.Toasts.Single().Content.Should().Be("first");
    }

    [AvaloniaFact]
    public async Task Queue_ZeroVisibleAndReplacementByKey_BoundsPendingAndReleasesCapacity()
    {
        // Arrange
        await using var fixture = new ToastTimingFixture(0);
        fixture.Host.MaxPendingToasts = 1;
        using var cts = new CancellationTokenSource();
        var key = new ToastKey("first");
        var toasts = fixture.Session.Toasts;
        var first = toasts.ShowAsync(key, "old", cancellationToken: cts.Token);

        // Act
        var duplicate = toasts.ShowAsync(key, "new");
        var excess = toasts.ShowAsync("excess");
        Dispatcher.UIThread.RunJobs();

        // Assert
        (await duplicate.WaitAsync(_timeout)).Should().Be(OverlayDismissal.QueueFull);
        (await toasts.UpdateAsync(key, "updated")).Should().BeTrue();
        (await excess.WaitAsync(_timeout)).Should().Be(OverlayDismissal.QueueFull);
        first.IsCompleted.Should().BeFalse();
        await cts.CancelAsync();
        (await first.WaitAsync(_timeout)).Should().Be(OverlayDismissal.Cancelled);
        var next = toasts.ShowAsync("next");
        Dispatcher.UIThread.RunJobs();
        next.IsCompleted.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task Queue_DefaultCapacity_RejectsSixtyFifthWaitingRequest()
    {
        // Arrange
        await using var fixture = new ToastTimingFixture(0);
        var pending = Enumerable.Range(0, 64).Select(i => fixture.Session.Toasts.ShowAsync(i.ToString())).ToArray();

        // Act
        var overflow = fixture.Session.Toasts.ShowAsync("overflow");
        Dispatcher.UIThread.RunJobs();

        // Assert
        (await overflow.WaitAsync(_timeout)).Should().Be(OverlayDismissal.QueueFull);
        pending.Should().OnlyContain(task => !task.IsCompleted);
    }
}

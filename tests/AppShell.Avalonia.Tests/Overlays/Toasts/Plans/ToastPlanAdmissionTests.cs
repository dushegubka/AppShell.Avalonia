namespace AppShell.Avalonia.Tests.Overlays.Toasts.Plans;

using System.Collections.Specialized;
using AwesomeAssertions;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Threading;
using global::AppShell.Avalonia.Overlays.Results;
using global::AppShell.Avalonia.Overlays.Toasts;
using global::AppShell.Avalonia.Overlays.Toasts.Plans;
using global::AppShell.Avalonia.Overlays.Toasts.Stack;
using global::AppShell.Avalonia.Tests.Overlays.Toasts.Stack.Support;

public sealed class ToastPlanAdmissionTests
{
    private static readonly TimeSpan _timeout = TimeSpan.FromSeconds(4);

    [AvaloniaTheory]
    [InlineData(ToastStackExecution.Inline)]
    [InlineData(ToastStackExecution.Background)]
    public async Task Overflow_DoesNotApplyDismissalsFromRejectedPlan(ToastStackExecution execution)
    {
        // Arrange
        await using var f = new ToastTimingFixture(3);
        f.Host.MaxPendingToasts = 1;
        f.Host.ToastStackPolicy = ToastStackPolicies.Custom(static (s, _) =>
                s.Items.Count == 4 ? new([], [s.Items[0].Id]) : new(s.Items.Select(t => t.Id).ToArray(), []),
            execution: execution);
        var shown = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        ((INotifyCollectionChanged)f.Host.Toasts).CollectionChanged += (_, _) =>
            shown.TrySetResult();
        var open = new List<Task<OverlayDismissal>>();
        foreach (var message in new[] { "a", "b", "c" })
        {
            open.Add(f.Session.Toasts.ShowAsync(message));
            await shown.Task.WaitAsync(_timeout);
            shown = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        }

        // Act
        var next = await f.Session.Toasts.ShowAsync("d").WaitAsync(_timeout);

        // Assert
        next.Should().Be(OverlayDismissal.QueueFull);
        open.Should().OnlyContain(task => !task.IsCompleted);
        f.Host.Toasts.Select(t => t.Content).Should().Equal("a", "b", "c");
        f.Clock.Timers.Should().HaveCount(3).And.OnlyContain(timer => !timer.IsDisposed);
    }

    [AvaloniaFact]
    public async Task Overflow_UsesSharedBudgetBeforePausingAnExistingTimer()
    {
        // Arrange
        await using var f = new ToastTimingFixture(2);
        f.Host.MaxPendingToasts = 2;
        f.Host.MaxVisibleInteractiveToasts = 0;
        f.Host.ToastStackPolicy = ToastStackPolicies.Custom(static (s, _) =>
                s.Items.Count == 1 ? new([s.Items[0].Id], []) : new([], []),
            appliesTo: static toast => !toast.IsInteractive);
        var first = f.Session.Toasts.ShowAsync("a");
        var waiting = f.Session.Toasts.ShowAsync<int, string>(3, static context => context.Input);
        Dispatcher.UIThread.RunJobs();

        // Act
        var next = f.Session.Toasts.ShowAsync("new");
        Dispatcher.UIThread.RunJobs();

        // Assert
        (await next.WaitAsync(_timeout)).Should().Be(OverlayDismissal.QueueFull);
        waiting.IsCompleted.Should().BeFalse();
        first.IsCompleted.Should().BeFalse();
        f.Clock.Timers.Should().ContainSingle().Which.IsDisposed.Should().BeFalse();
        f.Host.Toasts.Single().Content.Should().Be("a");
    }

    [AvaloniaTheory]
    [InlineData(ToastStackExecution.Inline, false)]
    [InlineData(ToastStackExecution.Background, false)]
    [InlineData(ToastStackExecution.Inline, true)]
    [InlineData(ToastStackExecution.Background, true)]
    public async Task Overflow_KeyedReplacementDoesNotEvictOriginalOrAnotherWaitingRequest(
        ToastStackExecution execution, bool replacePending)
    {
        // Arrange
        await using var f = new ToastTimingFixture(2);
        f.Host.MaxPendingToasts = 2;
        var key = new ToastKey("item");
        var first = replacePending ? f.Session.Toasts.ShowAsync("old") : f.Session.Toasts.ShowAsync(key, "old");
        var second = f.Session.Toasts.ShowAsync("b");
        await WaitForPairAsync(f);
        var waiting = replacePending
            ? f.Session.Toasts.ShowAsync(key, "waiting")
            : f.Session.Toasts.ShowAsync("waiting");
        Dispatcher.UIThread.RunJobs();
        f.Host.ToastStackPolicy = ToastStackPolicies.Custom(static (s, _) =>
                s.Items.Any(item => Equals(item.PolicyData, "new"))
                    ? new([], [])
                    : new(s.Items.Take(2).Select(item => item.Id).ToArray(), []),
            execution: execution, selectData: static toast => toast.Content);

        // Act
        var replacement = f.Session.Toasts.ShowAsync(key, "new");
        Dispatcher.UIThread.RunJobs();

        // Assert
        (await replacement.WaitAsync(_timeout)).Should().Be(OverlayDismissal.QueueFull);
        first.IsCompleted.Should().BeFalse();
        second.IsCompleted.Should().BeFalse();
        waiting.IsCompleted.Should().BeFalse();
        f.Host.Toasts.Select(t => t.Content).Should().Equal("old", "b");
        (await f.Session.Toasts.UpdateAsync(key, "updated")).Should().BeTrue();
        if (!replacePending)
        {
            f.Host.Toasts[0].Content.Should().Be("updated");
        }
    }

    [AvaloniaFact]
    public async Task HiddenPlan_FreesSlotForRegularPendingToast_UsesNetWaitingCount()
    {
        // Arrange
        await using var f = new ToastTimingFixture(1);
        f.Host.MaxPendingToasts = 2;
        f.Host.ToastStackPolicy = ToastStackPolicies.Custom(static (s, _) =>
                s.Items.Count == 1 ? new([s.Items[0].Id], []) : new([], []),
            appliesTo: static toast => !Equals(toast.Content, "regular"));
        var first = f.Session.Toasts.ShowAsync("a");
        var regular = f.Session.Toasts.ShowAsync("regular");
        Dispatcher.UIThread.RunJobs();

        // Act
        var next = f.Session.Toasts.ShowAsync("c");
        Dispatcher.UIThread.RunJobs();

        // Assert
        f.Host.Toasts.Single().Content.Should().Be("regular");
        (await f.Session.Toasts.ShowAsync("overflow").WaitAsync(_timeout)).Should().Be(OverlayDismissal.QueueFull);
        new[] { first, regular, next }.Should().OnlyContain(task => !task.IsCompleted);
    }

    [AvaloniaFact]
    public async Task BackgroundBurst_RejectsBothExcessArrivalsBeforeTouchingVisibleToasts()
    {
        // Arrange
        await using var f = new ToastTimingFixture(2);
        f.Host.MaxPendingToasts = 2;
        f.Host.ToastStackPolicy = ToastStackPolicies.Custom(static (s, _) =>
                s.Items.Count <= 2 ? new(s.Items.Select(t => t.Id).ToArray(), []) : new([], []),
            execution: ToastStackExecution.Background);
        var first = f.Session.Toasts.ShowAsync("a");
        var second = f.Session.Toasts.ShowAsync("b");
        await WaitForPairAsync(f);

        // Act
        var c = f.Session.Toasts.ShowAsync("c");
        var d = f.Session.Toasts.ShowAsync("d");
        var result = await Task.WhenAll(c, d).WaitAsync(_timeout);

        // Assert
        result.Should().OnlyContain(reason => reason == OverlayDismissal.QueueFull);
        f.Host.Toasts.Select(t => t.Content).Should().Equal("a", "b");
        f.Clock.Timers.Should().HaveCount(2).And.OnlyContain(timer => !timer.IsDisposed);
        first.IsCompleted.Should().BeFalse();
        second.IsCompleted.Should().BeFalse();
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task UndecidedReplacement_OnCloseOrCancellation_PreservesTheCommittedOutcome(bool close)
    {
        // Arrange
        await using var f = new ToastTimingFixture(1);
        var key = new ToastKey("job");
        var first = f.Session.Toasts.ShowAsync(key, "old");
        Dispatcher.UIThread.RunJobs();
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        f.Host.ToastStackPolicy = ToastStackPolicies.Custom((s, token) =>
        {
            if (Equals(s.Items[0].PolicyData, "new"))
            {
                started.TrySetResult();
                release.Task.WaitAsync(_timeout, token).GetAwaiter().GetResult();
            }

            return new([s.Items[0].Id], []);
        }, execution: ToastStackExecution.Background, selectData: static toast => toast.Content);
        using var cancel = new CancellationTokenSource();
        var next = f.Session.Toasts.ShowAsync(key, "new", cancellationToken: cancel.Token);
        try
        {
            await started.Task.WaitAsync(_timeout);

            // Act
            if (close)
            {
                f.Window.Close();
            }
            else
            {
                await cancel.CancelAsync();
            }

            // Assert
            if (close)
            {
                (await first.WaitAsync(_timeout)).Should().Be(OverlayDismissal.HostClosed);
                (await next.WaitAsync(_timeout)).Should().Be(OverlayDismissal.HostClosed);
            }
            else
            {
                (await next.WaitAsync(_timeout)).Should().Be(OverlayDismissal.Cancelled);
                (await f.Session.Toasts.UpdateAsync(key, "updated")).Should().BeTrue();
                first.IsCompleted.Should().BeFalse();
                f.Host.Toasts.Single().Content.Should().Be("updated");
            }
        }
        finally
        {
            release.TrySetResult();
        }
    }

    private static async Task WaitForPairAsync(ToastTimingFixture fixture)
    {
        if (fixture.Host.Toasts.Count == 2)
        {
            return;
        }

        var visible = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var changes = (INotifyCollectionChanged)fixture.Host.Toasts;
        changes.CollectionChanged += OnChange;
        try
        {
            await visible.Task.WaitAsync(_timeout);
        }
        finally
        {
            changes.CollectionChanged -= OnChange;
        }

        void OnChange(object? sender, NotifyCollectionChangedEventArgs args)
        {
            if (fixture.Host.Toasts.Count == 2)
            {
                visible.TrySetResult();
            }
        }
    }
}

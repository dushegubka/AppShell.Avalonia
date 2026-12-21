namespace AppShell.Avalonia.Tests.Overlays.Toasts.Plans;

using System.Collections.Specialized;
using AwesomeAssertions;
using global::AppShell.Avalonia.Overlays.Results;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Threading;
using global::AppShell.Avalonia.Overlays.Toasts;
using global::AppShell.Avalonia.Overlays.Toasts.Plans;
using global::AppShell.Avalonia.Overlays.Toasts.Stack;
using global::AppShell.Avalonia.Tests.Overlays.Toasts.Stack.Support;

public sealed class ToastUpdatePlanTests
{
    private static readonly TimeSpan _timeout = TimeSpan.FromSeconds(5);

    [AvaloniaFact]
    public async Task BackgroundDecision_ClosesBeforeWorkerReturns_CannotChangeNextWindow()
    {
        // Arrange
        await using var old = new ToastTimingFixture(1);
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var returned = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var release = new ManualResetEvent(false);
        old.Host.ToastStackPolicy = ToastStackPolicies.Custom((snapshot, _) =>
        {
            started.TrySetResult();
            release.WaitOne(_timeout);
            returned.TrySetResult();
            return new([], [snapshot.Items.Single().Id]);
        }, execution: ToastStackExecution.Background);
        var key = new ToastKey("job");
        var first = old.Session.Toasts.ShowAsync(key, "old");
        await started.Task.WaitAsync(_timeout);
        old.Window.Close();

        // Act
        await using var next = new ToastTimingFixture(1);
        var current = next.Session.Toasts.ShowAsync(key, "new");
        release.Set();
        await returned.Task.WaitAsync(_timeout);
        Dispatcher.UIThread.RunJobs();

        // Assert
        (await first.WaitAsync(_timeout)).Should().Be(OverlayDismissal.HostClosed);
        old.Host.Toasts.Should().BeEmpty();
        next.Host.Toasts.Should().ContainSingle().Which.Content.Should().Be("new");
        current.IsCompleted.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task KeyedReplacement_RemovalClosesWindowWhileUpdating_CompletesBothRequests()
    {
        // Arrange
        await using var f = new ToastTimingFixture(1);
        var window = f.Window;
        var key = new ToastKey("job");
        var toasts = f.Session.Toasts;
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        f.Host.ToastStackPolicy = ToastStackPolicies.Custom((snapshot, token) =>
        {
            started.TrySetResult();
            token.WaitHandle.WaitOne(_timeout);
            return new([], [snapshot.Items.Single().Id]);
        }, appliesTo: static toast => Equals(toast.Content, "held"), execution: ToastStackExecution.Background);
        var original = toasts.ShowAsync(key, "old");
        Dispatcher.UIThread.RunJobs();
        var replacement = toasts.ShowAsync(key, "held");
        await started.Task.WaitAsync(_timeout);
        ((INotifyCollectionChanged)f.Host.Toasts).CollectionChanged += (_, change) =>
        {
            if (change.Action == NotifyCollectionChangedAction.Remove)
            {
                window.Close();
            }
        };

        // Act
        await toasts.UpdateAsync(key, "ready").WaitAsync(_timeout);

        // Assert
        f.Host.Toasts.Should().BeEmpty();
        (await original.WaitAsync(_timeout)).Should().Be(OverlayDismissal.Replaced);
        (await replacement.WaitAsync(_timeout)).Should().Be(OverlayDismissal.HostClosed);
    }

    [AvaloniaFact]
    public async Task KeyedReplacement_CancelLatestUndecidedRequest_RetainsCommittedMessage()
    {
        // Arrange
        await using var f = new ToastTimingFixture(1);
        var key = new ToastKey("job");
        var toasts = f.Session.Toasts;
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        f.Host.ToastStackPolicy = ToastStackPolicies.Custom((snapshot, token) =>
        {
            started.TrySetResult();
            token.WaitHandle.WaitOne(_timeout);
            return new([], [snapshot.Items.Single().Id]);
        }, appliesTo: static toast => toast.Content is "first" or "second", execution: ToastStackExecution.Background);
        var original = toasts.ShowAsync(key, "old");
        Dispatcher.UIThread.RunJobs();
        var first = toasts.ShowAsync(key, "first");
        await started.Task.WaitAsync(_timeout);
        using var cancel = new CancellationTokenSource();

        // Act
        var second = toasts.ShowAsync(key, "second", cancellationToken: cancel.Token);
        (await first.WaitAsync(_timeout)).Should().Be(OverlayDismissal.Replaced);
        await cancel.CancelAsync();

        // Assert
        (await second.WaitAsync(_timeout)).Should().Be(OverlayDismissal.Cancelled);
        original.IsCompleted.Should().BeFalse();
        f.Host.Toasts.Should().ContainSingle().Which.Content.Should().Be("old");
        (await toasts.UpdateAsync(key, "ready").WaitAsync(_timeout)).Should().BeTrue();
        f.Host.Toasts.Single().Content.Should().Be("ready");
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task KeyedReplacement_LeavesBackgroundPolicy_KeepsOnlyLatestToast(bool update)
    {
        // Arrange
        await using var f = new ToastTimingFixture(2);
        var key = new ToastKey("job");
        var toasts = f.Session.Toasts;
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        f.Host.ToastStackPolicy = ToastStackPolicies.Custom((snapshot, token) =>
        {
            started.TrySetResult();
            token.WaitHandle.WaitOne(_timeout);
            return new([], [snapshot.Items.Single().Id]);
        }, appliesTo: static toast => Equals(toast.Content, "held"), execution: ToastStackExecution.Background);
        var original = toasts.ShowAsync(key, "old");
        Dispatcher.UIThread.RunJobs();
        var replacement = toasts.ShowAsync(key, "held");
        await started.Task.WaitAsync(_timeout);

        // Act
        Task<OverlayDismissal> current;
        if (update)
        {
            (await toasts.UpdateAsync(key, "ready").WaitAsync(_timeout)).Should().BeTrue();
            current = replacement;
        }
        else
        {
            current = toasts.ShowAsync(key, "ready");
        }

        Dispatcher.UIThread.RunJobs();

        // Assert
        f.Host.Toasts.Should().ContainSingle().Which.Content.Should().Be("ready");
        (await original.WaitAsync(_timeout)).Should().Be(OverlayDismissal.Replaced);
        if (!update)
        {
            (await replacement.WaitAsync(_timeout)).Should().Be(OverlayDismissal.Replaced);
        }

        (await toasts.UpdateAsync(key, "latest").WaitAsync(_timeout)).Should().BeTrue();
        f.Host.Toasts.Single().Content.Should().Be("latest");
        current.IsCompleted.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task ClassificationFailure_PreservesTheVisibleEntryAndDuration()
    {
        // Arrange
        await using var f = new ToastTimingFixture(1);
        var key = new ToastKey("job");
        f.Host.ToastStackPolicy = ToastStackPolicies.Custom(
            static (snapshot, _) => new([snapshot.Items.Single().Id], []),
            appliesTo: static item => Equals(item.Content, "failed") ? throw new FormatException() : true);
        var shown = f.Session.Toasts.ShowAsync(key, "loading", TimeSpan.FromSeconds(7));
        Dispatcher.UIThread.RunJobs();

        // Act
        Func<Task> change = () => f.Session.Toasts.UpdateAsync(key, "failed", TimeSpan.FromSeconds(1))
            .WaitAsync(_timeout);

        // Assert
        await change.Should().ThrowAsync<FormatException>();
        f.Host.Toasts.Single().Content.Should().Be("loading");
        f.Clock.Timers.Should().ContainSingle().Which.Delay.Should().Be(TimeSpan.FromSeconds(7));
        shown.IsCompleted.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task ContentChanged_ReplacingPolicy_DiscardsPreviousClassification()
    {
        // Arrange
        await using var f = new ToastTimingFixture(1);
        var key = new ToastKey("job");
        f.Host.ToastStackPolicy =
            ToastStackPolicies.Custom(static (snapshot, _) => new([snapshot.Items.Single().Id], []));
        var pending = f.Session.Toasts.ShowAsync(key, "loading");
        Dispatcher.UIThread.RunJobs();
        var toast = f.Host.Toasts.Single();
        toast.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(toast.Content))
            {
                f.Host.ToastStackPolicy = ToastStackPolicies.Custom(
                    static (_, _) => new([], []), appliesTo: static _ => false);
            }
        };

        // Act
        await f.Session.Toasts.UpdateAsync(key, "done").WaitAsync(_timeout);
        Dispatcher.UIThread.RunJobs();

        // Assert
        f.Host.Toasts.Should().ContainSingle().Which.Should().BeSameAs(toast);
        toast.Content.Should().Be("done");
        pending.IsCompleted.Should().BeFalse();
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ChangingContent_ReclassifiesOnlyTheUpdatedToast(bool initiallyManaged)
    {
        // Arrange
        await using var f = new ToastTimingFixture(2);
        var key = new ToastKey("job");
        var calls = 0;
        f.Host.ToastStackPolicy = ToastStackPolicies.Custom(
            static (_, _) => new([], []),
            appliesTo: item =>
            {
                calls++;
                return Equals(item.Content, "held");
            });
        var item = f.Session.Toasts.ShowAsync(key, initiallyManaged ? "held" : "ready");
        _ = f.Session.Toasts.ShowAsync("ordinary");
        Dispatcher.UIThread.RunJobs();
        var before = calls;

        // Act
        (await f.Session.Toasts.UpdateAsync(key, initiallyManaged ? "ready" : "held").WaitAsync(_timeout))
            .Should().BeTrue();
        Dispatcher.UIThread.RunJobs();

        // Assert
        calls.Should().Be(before + 1);
        f.Host.Toasts.Count.Should().Be(initiallyManaged ? 2 : 1);
        f.Host.Toasts.Should().Contain(entry => Equals(entry.Content, "ordinary"));
        item.IsCompleted.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task BackgroundDecision_StaleDismissalCannotDiscardUpdatedToast()
    {
        // Arrange
        await using var f = new ToastTimingFixture(1);
        var key = new ToastKey("job");
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var revised = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var release = new ManualResetEvent(false);
        f.Host.ToastStackPolicy = ToastStackPolicies.Custom((snapshot, _) =>
        {
            var item = snapshot.Items.Single();
            if (Equals(item.PolicyData, "loading"))
            {
                started.TrySetResult();
                release.WaitOne(_timeout);
                return new([], [item.Id]);
            }

            revised.TrySetResult();
            return new([item.Id], []);
        }, execution: ToastStackExecution.Background, selectData: static item => item.Content);
        var pending = f.Session.Toasts.ShowAsync(key, "loading");

        // Act
        try
        {
            await started.Task.WaitAsync(_timeout);
            (await f.Session.Toasts.UpdateAsync(key, "failed").WaitAsync(_timeout)).Should().BeTrue();
        }
        finally
        {
            release.Set();
        }

        // Assert
        await Task.WhenAny(revised.Task, pending).WaitAsync(_timeout);
        revised.Task.IsCompletedSuccessfully.Should().BeTrue();
        pending.IsCompleted.Should().BeFalse();
    }
}

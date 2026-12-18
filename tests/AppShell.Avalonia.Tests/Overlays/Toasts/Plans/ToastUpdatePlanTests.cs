namespace AppShell.Avalonia.Tests.Overlays.Toasts.Plans;

using AwesomeAssertions;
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

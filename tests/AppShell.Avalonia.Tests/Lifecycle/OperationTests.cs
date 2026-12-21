namespace AppShell.Avalonia.Tests.Lifecycle;

using AwesomeAssertions;
using Support;
using global::Avalonia.Headless.XUnit;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Lifecycle;
using global::AppShell.Avalonia.Tests.Navigation.Pages.Support;
using global::AppShell.Avalonia.Tests.Overlays.Toasts.Stack.Support;

public sealed class OperationTests
{
    private static readonly TimeSpan _limit = TimeSpan.FromSeconds(4);

    [AvaloniaFact]
    public async Task Add_ActiveOwner_SeesAssignedHandleAndCanCancelOnlyTheWait()
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        var life = new ShellLifecycle();
        AppShell.SetLifecycle(fixture.Section, life);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var handles = new List<LifecycleOperation>(1);
        LifecycleOperation? observed = null;
        var handle = LifecycleOperation.WhileActive(token =>
        {
            observed = handles.Single();
            return release.Task.WaitAsync(token);
        });
        handles.Add(handle);

        // Act
        life.Add(handle);
        Func<Task> wait = () => handle.WaitAsync(new CancellationToken(true)).WaitAsync(_limit);

        // Assert
        observed.Should().BeSameAs(handle);
        await wait.Should().ThrowAsync<OperationCanceledException>();
        handle.IsRunning.Should().BeTrue();
        release.SetResult();
        await handle.WaitAsync().WaitAsync(_limit);
        handle.IsCompleted.Should().BeTrue();
    }

    [AvaloniaFact]
    public async Task Restart_CoalescesChangesUntilCancelledHandlerFinishes()
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        var life = new ShellLifecycle();
        AppShell.SetLifecycle(fixture.Section, life);
        var input = new LifecycleInput();
        var calls = new List<CancellationToken>();
        var first = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var operation = LifecycleOperation.WhileActive(token =>
        {
            calls.Add(token);
            return calls.Count == 1 ? first.Task : Task.CompletedTask;
        }).RestartOn(input, nameof(input.Query));
        calls.Should().BeEmpty();
        life.Add(operation);

        // Act
        try
        {
            input.ChangeEnabled(true);
            calls.Single().IsCancellationRequested.Should().BeFalse();
            input.Search("x");
            input.Search("xy");

            // Assert
            calls.Single().IsCancellationRequested.Should().BeTrue();
        }
        finally
        {
            first.TrySetResult();
        }

        await operation.WaitAsync().WaitAsync(_limit);
        calls.Should().HaveCount(2);
        operation.IsCompleted.Should().BeTrue();
        input.SendAll();
        calls.Should().HaveCount(3);
        AppShell.SetLifecycle(fixture.Section, null);
        input.Search("after removal");
        input.Observers.Should().Be(0);
        calls.Should().HaveCount(3);
    }

    [AvaloniaFact]
    public async Task Policy_ReevaluationOnlyRunsOnRisingEdge()
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        var input = new LifecycleInput();
        var count = 0;
        var life = new ShellLifecycle();
        life.Add(LifecycleOperation.Create(_ =>
            {
                ++count;
                return Task.CompletedTask;
            }).While(state => input.Enabled && state.IsCurrent)
            .ReevaluateOn(input, nameof(input.Enabled)));
        AppShell.SetLifecycle(fixture.Section, life);

        // Act
        input.ChangeEnabled(true);
        input.ChangeEnabled(true);
        input.ChangeEnabled(false);
        fixture.Shell.SelectedIndex = 1;
        input.ChangeEnabled(true);

        // Assert
        count.Should().Be(1);
        fixture.Shell.SelectedIndex = 0;
        count.Should().Be(2);
    }

    [AvaloniaFact]
    public async Task Debounce_UsesSessionTimeAndCancelsObsoleteDelays()
    {
        // Arrange
        var clock = new ManualClock();
        await using var fixture = new PageScopeNavigationFixture(timeProvider: clock);
        var input = new LifecycleInput();
        var values = new List<string>();
        var life = new ShellLifecycle();
        var search = LifecycleOperation.WhileActive(_ =>
        {
            values.Add(input.Query);
            return Task.CompletedTask;
        }).RestartOn(input, nameof(input.Query)).Debounce(TimeSpan.FromMilliseconds(300));
        life.Add(search);
        AppShell.SetLifecycle(fixture.Section, life);

        // Act
        input.Search("first");
        input.Search("last");
        await Task.Yield();
        values.Should().BeEmpty();
        var timer = clock.Timers.Single(timer => !timer.IsDisposed);
        timer.InvokeCallback();
        await search.WaitAsync().WaitAsync(_limit);

        // Assert
        timer.Delay.Should().Be(TimeSpan.FromMilliseconds(300));
        values.Should().Equal("last");
    }

    [AvaloniaFact]
    public async Task FailedOnce_RequiresExplicitRetryAndDoesNotBlockOthers()
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        var attempts = 0;
        var errors = new List<Exception>();
        var other = 0;
        var life = new ShellLifecycle();
        var once = LifecycleOperation.Once(_ =>
            ++attempts == 1 ? throw new InvalidOperationException() : Task.CompletedTask).OnError(errors.Add);
        life.Add(once);
        life.Once(_ =>
        {
            other++;
            return Task.CompletedTask;
        });
        AppShell.SetLifecycle(fixture.Section, life);

        // Act
        fixture.Shell.SelectedIndex = 1;
        fixture.Shell.SelectedIndex = 0;

        // Assert
        other.Should().Be(1);
        errors.Should().ContainSingle();
        attempts.Should().Be(1);
        once.HasError.Should().BeTrue();
        once.RetryCommand.CanExecute(null).Should().BeTrue();
        Func<Task> wait = () => once.WaitAsync().WaitAsync(_limit);
        await wait.Should().ThrowAsync<InvalidOperationException>();
        once.RetryCommand.Execute(null);
        await once.WaitAsync().WaitAsync(_limit);
        once.IsCompleted.Should().BeTrue();
        once.Error.Should().BeNull();
        once.RetryCommand.CanExecute(null).Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task ManualCancel_RemainsPausedUntilExplicitRestart()
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        var calls = 0;
        var life = new ShellLifecycle();
        var operation = LifecycleOperation.WhileActive(token =>
            ++calls == 1 ? Task.Delay(Timeout.Infinite, token) : Task.CompletedTask);
        life.Add(operation);
        AppShell.SetLifecycle(fixture.Section, life);

        // Act
        operation.CancelCommand.Execute(null);
        Func<Task> wait = () => operation.WaitAsync().WaitAsync(_limit);
        await wait.Should().ThrowAsync<OperationCanceledException>();
        fixture.Shell.SelectedIndex = 1;
        fixture.Shell.SelectedIndex = 0;

        // Assert
        calls.Should().Be(1);
        operation.IsCanceled.Should().BeTrue();
        await operation.RestartAsync().WaitAsync(_limit);
        calls.Should().Be(2);
    }

    [AvaloniaFact]
    public async Task Observable_DeliversOnUiThreadAndUnsubscribesOnRemoval()
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        var source = new LifecycleStream();
        var life = new ShellLifecycle();
        var restarted = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var runs = 0;
        life.Add(LifecycleOperation.WhileActive(_ =>
        {
            if (++runs == 2)
            {
                restarted.SetResult(global::Avalonia.Threading.Dispatcher.UIThread.CheckAccess());
            }

            return Task.CompletedTask;
        }).RestartOn(source));
        AppShell.SetLifecycle(fixture.Section, life);

        // Act
        await Task.Run(source.Emit, TestContext.Current.CancellationToken);
        var onDispatcher = await restarted.Task.WaitAsync(_limit);
        fixture.Shell.Items.Remove(fixture.Section);

        // Assert
        onDispatcher.Should().BeTrue();
        source.Subscribed.Should().BeFalse();
        life.IsRemoved.Should().BeTrue();
    }

    [AvaloniaFact]
    public async Task Retry_WhileDisallowed_DoesNotRunOrLoseError()
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        var life = new ShellLifecycle();
        var operation = LifecycleOperation.WhileActive(_ => throw new FormatException());
        life.Add(operation);
        AppShell.SetLifecycle(fixture.Section, life);

        // Act
        fixture.Shell.SelectedIndex = 1;

        // Assert
        operation.RetryCommand.CanExecute(null).Should().BeFalse();
        operation.Error.Should().BeOfType<FormatException>();
    }
}

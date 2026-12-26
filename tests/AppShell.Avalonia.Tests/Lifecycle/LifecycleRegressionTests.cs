namespace AppShell.Avalonia.Tests.Lifecycle;

using AwesomeAssertions;
using Support;
using global::Avalonia.Headless.XUnit;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Lifecycle;
using global::AppShell.Avalonia.Tests.Navigation.Pages.Support;
using global::AppShell.Avalonia.Navigation.Session;

public sealed class LifecycleRegressionTests
{
    private static readonly TimeSpan _limit = TimeSpan.FromSeconds(4);

    [AvaloniaFact]
    public async Task SubscriptionFailure_RollsBackAndReconnectsAllSourcesOnRetry()
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        var input = new LifecycleInput();
        var first = new LifecycleStream();
        var middle = new LifecycleStream { ThrowOnSubscribe = true };
        var last = new LifecycleStream();
        var life = new ShellLifecycle();
        var runs = 0;
        var operation = LifecycleOperation.WhileActive(_ =>
        {
            runs++;
            return Task.CompletedTask;
        }).RestartOn(input).RestartOn(first).RestartOn(middle).RestartOn(last);
        life.Add(operation);

        // Act
        AppShell.SetLifecycle(fixture.Section, life);
        operation.Error.Should().BeOfType<FormatException>();
        first.Subscribed.Should().BeFalse();
        input.Observers.Should().Be(0);
        runs.Should().Be(0);

        middle.ThrowOnSubscribe = false;
        await operation.RetryAsync().WaitAsync(_limit);
        input.SendAll();
        first.Emit();
        middle.Emit();
        last.Emit();

        // Assert
        input.Observers.Should().Be(1);
        runs.Should().Be(5);
        AppShell.SetLifecycle(fixture.Section, null);
        input.Observers.Should().Be(0);
        first.Subscribed.Should().BeFalse();
        middle.Subscribed.Should().BeFalse();
        last.Subscribed.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task RemoveDuringFirstActivation_CancelsRemainingWaitersWithoutStartingWork()
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        var page = fixture.Section.CurrentPage!;
        var owner = new ShellLifecycle();
        var started = false;
        owner.Once(_ =>
        {
            AppShell.SetLifecycle(page, null);
            return Task.CompletedTask;
        });
        var pending = LifecycleOperation.Once(_ =>
        {
            started = true;
            return Task.CompletedTask;
        });
        owner.Add(pending);
        var wait = pending.WaitAsync();

        // Act
        AppShell.SetLifecycle(page, owner);
        await fixture.Session.WhenPagesReleasedAsync().WaitAsync(_limit);

        // Assert
        owner.IsRemoved.Should().BeTrue();
        started.Should().BeFalse();
        pending.IsCanceled.Should().BeTrue();
        wait.IsCanceled.Should().BeTrue();
        pending.WaitAsync().IsCanceled.Should().BeTrue();
    }

    [AvaloniaFact]
    public async Task RemovingOwner_DisablesCommandsAndReleasesPendingWaiters()
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        var life = new ShellLifecycle();
        var pending = LifecycleOperation.Once(_ => Task.CompletedTask).While(_ => false);
        var done = LifecycleOperation.Once(_ => Task.CompletedTask);
        life.Add(pending);
        life.Add(done);
        AppShell.SetLifecycle(fixture.Section, life);
        var wait = pending.WaitAsync();
        var notifications = 0;
        done.RestartCommand.CanExecuteChanged += (_, _) => notifications++;

        // Act
        AppShell.SetLifecycle(fixture.Section, null);

        // Assert
        Func<Task> observe = () => wait.WaitAsync(_limit);
        await observe.Should().ThrowAsync<OperationCanceledException>();
        notifications.Should().BeGreaterThan(0);
        done.RestartCommand.CanExecute(null).Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task ScopedPage_ChangingSession_DrainsBeforeOriginalScopeCloses()
    {
        // Arrange
        var page = new RegisteredPage(new object());
        var scope = new TrackingServiceScope(new PageProvider(page));
        await using var fixture = new PageScopeNavigationFixture(pageScopeFactory: new ScopeFactory(scope));
        await using var replacement = new AppShellSession();
        var life = new ShellLifecycle();
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        CancellationToken observed = default;
        life.Once(token =>
        {
            observed = token;
            return gate.Task;
        });
        AppShell.SetLifecycle(page, life);
        await fixture.Session.Navigation.PushAsync<RegisteredPage>();

        // Act
        fixture.Shell.Session = replacement;
        var closing = fixture.Session.DisposeAsync().AsTask();
        try
        {
            // Assert
            observed.IsCancellationRequested.Should().BeTrue();
            scope.DisposeCount.Should().Be(0);
        }
        finally
        {
            gate.TrySetResult();
        }

        await closing.WaitAsync(_limit);
        scope.DisposeCount.Should().Be(1);
    }

    [AvaloniaFact]
    public async Task BackgroundBurst_QueuesOnlyOneRestartBeforeUiResumes()
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        var source = new LifecycleStream();
        var calls = 0;
        var life = new ShellLifecycle();
        life.Add(LifecycleOperation.WhileActive(_ =>
        {
            calls++;
            return Task.CompletedTask;
        }).RestartOn(source));
        AppShell.SetLifecycle(fixture.Section, life);

        // Act
        var producer = new Thread(() =>
        {
            for (var index = 0; index < 100; index++)
            {
                source.Emit();
            }
        });
        producer.Start();
        producer.Join(_limit).Should().BeTrue();
        global::Avalonia.Threading.Dispatcher.UIThread.RunJobs();

        // Assert
        calls.Should().Be(2);
    }

    [AvaloniaFact]
    public async Task SwitchSession_PreservesTheSamePageAndSingleInitialization()
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        await using var replacement = new AppShellSession();
        var life = new ShellLifecycle();
        var count = 0;
        life.Once(_ =>
        {
            count++;
            return Task.CompletedTask;
        });
        AppShell.SetLifecycle(fixture.Section.CurrentPage!, life);

        // Act
        fixture.Shell.Session = replacement;
        await fixture.Session.DisposeAsync();

        // Assert
        life.IsActive.Should().BeTrue();
        count.Should().Be(1);
        fixture.Shell.SelectedIndex = 1;
        life.IsActive.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task RetryInErrorCallback_WaitsForTheNewAttempt()
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        var life = new ShellLifecycle();
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        Task? retry = null;
        var operation = LifecycleOperation.Once(_ => retry is null ? throw new FormatException() : gate.Task);
        operation.OnError(_ => retry = operation.RetryAsync());
        life.Add(operation);

        // Act
        AppShell.SetLifecycle(fixture.Section, life);
        var wasWaiting = retry is { IsCompleted: false };
        gate.TrySetResult();

        // Assert
        wasWaiting.Should().BeTrue();
        await retry!.WaitAsync(_limit);
    }

    [AvaloniaFact]
    public async Task Cancel_DoesNotFreezePolicy()
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        var input = new LifecycleInput();
        input.ChangeEnabled(true);
        var life = new ShellLifecycle();
        var operation = LifecycleOperation.Create(_ => Task.CompletedTask)
            .While(_ => input.Enabled)
            .ReevaluateOn(input, nameof(input.Enabled));
        life.Add(operation);
        AppShell.SetLifecycle(fixture.Section, life);

        // Act
        operation.Cancel();
        input.ChangeEnabled(false);

        // Assert
        operation.RestartCommand.CanExecute(null).Should().BeFalse();
        input.ChangeEnabled(true);
        operation.RestartCommand.CanExecute(null).Should().BeTrue();
    }

    [AvaloniaFact]
    public async Task ThrowingSubscription_CannotPreventRemainingUnsubscriptions()
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        var first = new LifecycleStream { ThrowOnDispose = true };
        var second = new LifecycleStream();
        var life = new ShellLifecycle();
        var errors = new List<Exception>();
        life.Failed += (_, error) => errors.Add(error);
        life.Add(LifecycleOperation.WhileActive(_ => Task.CompletedTask).RestartOn(first).RestartOn(second));
        AppShell.SetLifecycle(fixture.Section, life);

        // Act
        AppShell.SetLifecycle(fixture.Section, null);

        // Assert
        errors.Should().ContainSingle();
        second.Subscribed.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task ThrowingSubscriber_CannotPreventCancellation()
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        var life = new ShellLifecycle();
        var stopped = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var operation = LifecycleOperation.WhileActive(async token =>
        {
            using var registration = token.Register(() => stopped.TrySetResult());
            await stopped.Task.WaitAsync(_limit);
        });
        operation.PropertyChanged += (_, _) =>
        {
            if (operation.State == LifecycleOperationState.Canceling)
            {
                throw new FormatException();
            }
        };
        life.Add(operation);
        AppShell.SetLifecycle(fixture.Section, life);

        // Act
        AppShell.SetLifecycle(fixture.Section, null);

        // Assert
        stopped.Task.IsCompleted.Should().BeTrue();
        await fixture.Session.WhenPagesReleasedAsync().WaitAsync(_limit);
    }
}

namespace AppShell.Avalonia.Tests.Lifecycle;

using AwesomeAssertions;
using global::Avalonia.Headless.XUnit;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Lifecycle;
using global::AppShell.Avalonia.Tests.Lifecycle.Support;
using global::AppShell.Avalonia.Tests.Navigation.Pages.Support;

public sealed class OperationPolicyTests
{
    [AvaloniaFact]
    public async Task WhileCurrent_OnAnActiveOwner_SeesTheAssignedHandleDuringStartup()
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        var life = new ShellLifecycle();
        AppShell.SetLifecycle(fixture.Section, life);
        LifecycleOperation? registered = null;
        LifecycleOperation? observed = null;

        // Act
        registered = LifecycleOperation.WhileCurrent(_ =>
        {
            observed = registered;
            return Task.CompletedTask;
        });
        life.Add(registered);

        // Assert
        await registered.WaitAsync().WaitAsync(PageScopeNavigationFixture.Timeout);
        observed.Should().BeSameAs(registered);
    }

    [AvaloniaFact]
    public async Task RestartWhileCanceling_UsesCurrentPolicyAndDiscardsOldFailure()
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        var input = new LifecycleInput();
        input.ChangeEnabled(true);
        var life = new ShellLifecycle();
        var calls = 0;
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var op = LifecycleOperation.Create(_ => ++calls == 1 ? gate.Task : Task.CompletedTask)
            .While(state => input.Enabled ? state.IsCurrent : throw new FormatException())
            .ReevaluateOn(input, nameof(input.Enabled))
            .RestartOn(input, nameof(input.Query));
        life.Add(op);
        AppShell.SetLifecycle(fixture.Section, life);

        // Act
        Task completion;
        try
        {
            input.ChangeEnabled(false);
            input.ChangeEnabled(true);
            input.Search("updated");
            completion = op.WaitAsync();
        }
        finally
        {
            gate.TrySetResult();
        }

        // Assert
        await completion.WaitAsync(PageScopeNavigationFixture.Timeout);
        op.IsCompleted.Should().BeTrue();
        calls.Should().Be(2);
    }

    [AvaloniaFact]
    public async Task RestartAsync_PolicyClosed_BothWaitersCompleteWithTheSameRun()
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        var input = new LifecycleInput();
        var life = new ShellLifecycle();
        var calls = 0;
        var operation = LifecycleOperation.Create(_ =>
        {
            calls++;
            return Task.CompletedTask;
        }).While(_ => input.Enabled).ReevaluateOn(input, nameof(input.Enabled));
        life.Add(operation);
        AppShell.SetLifecycle(fixture.Section, life);

        // Act
        var first = operation.RestartAsync();
        var second = operation.RestartAsync();
        calls.Should().Be(0);
        input.ChangeEnabled(true);

        // Assert
        await Task.WhenAll(first, second).WaitAsync(PageScopeNavigationFixture.Timeout);
        calls.Should().Be(1);
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ReevaluateAndRestart_SameSourceDisablesWork_ShouldRespectPolicy(bool restartFirst)
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        var input = new LifecycleInput();
        input.ChangeEnabled(true);
        var life = new ShellLifecycle();
        var starts = new List<bool>();
        var op = LifecycleOperation.Create(_ =>
        {
            starts.Add(input.Enabled);
            return Task.CompletedTask;
        }).While(state => input.Enabled && state.IsCurrent);
        if (restartFirst)
        {
            op.RestartOn(input).ReevaluateOn(input, nameof(input.Enabled));
        }
        else
        {
            op.ReevaluateOn(input, nameof(input.Enabled)).RestartOn(input);
        }

        life.Add(op);
        AppShell.SetLifecycle(fixture.Section, life);
        starts.Should().Equal(true);

        // Act
        input.ChangeEnabled(false);

        // Assert
        starts.Should().Equal(true);
        input.ChangeEnabled(true);
        starts.Should().Equal(true, true);
    }

    [AvaloniaFact]
    public async Task FailedPredicate_DoesNotAllowUnconditionalRetry()
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        var input = new LifecycleInput();
        input.ChangeEnabled(true);
        var life = new ShellLifecycle();
        var calls = 0;
        var op = LifecycleOperation.Create(_ =>
            {
                calls++;
                return Task.CompletedTask;
            }).While(state => input.Enabled ? state.IsCurrent : throw new InvalidOperationException())
            .ReevaluateOn(input, nameof(input.Enabled));
        life.Add(op);
        AppShell.SetLifecycle(fixture.Section, life);

        // Act
        input.ChangeEnabled(false);
        op.HasError.Should().BeTrue();
        var canRetry = op.RetryCommand.CanExecute(null);
        if (canRetry)
        {
            op.RetryCommand.Execute(null);
        }

        // Assert
        canRetry.Should().BeFalse();
        calls.Should().Be(1);
        input.ChangeEnabled(true);
        op.RetryCommand.CanExecute(null).Should().BeTrue();
        op.RetryCommand.Execute(null);
        calls.Should().Be(2);
    }
}

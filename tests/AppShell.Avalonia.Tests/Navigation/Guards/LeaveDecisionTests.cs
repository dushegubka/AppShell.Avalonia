namespace AppShell.Avalonia.Tests.Navigation.Guards;

using AwesomeAssertions;
using global::Avalonia.Headless.XUnit;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Tests.Navigation.Guards.Support;
using global::AppShell.Avalonia.Tests.Navigation.Pages.Support;

public sealed class LeaveDecisionTests
{
    private static readonly TimeSpan _timeout = PageScopeNavigationFixture.Timeout;

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task DecideAsync_WaitsBeforeLeavingAndUsesTheAnswer(bool answer)
    {
        // Arrange
        var pending = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var started = new TaskCompletionSource<Task>(TaskCreationOptions.RunContinuationsAsynchronously);
        var command = new SectionLeaveCommand(r => started.SetResult(r.DecideAsync(pending.Task.WaitAsync)));
        await using var f = new PageLeaveCommandFixture(command);
        await f.Section.PushAsync(f.Editor).WaitAsync(_timeout);

        // Act
        var back = f.Session.Navigation.GoBackAsync();
        var decision = await started.Task.WaitAsync(_timeout);
        back.IsCompleted.Should().BeFalse();
        pending.SetResult(answer);

        // Assert
        await decision.WaitAsync(_timeout);
        (await back.WaitAsync(_timeout)).Should().Be(answer ? NavigationResult.Completed : NavigationResult.Rejected);
        f.Section.CurrentPage.Should().BeSameAs(answer ? f.Root : f.Editor);
    }

    [AvaloniaFact]
    public async Task DecideAsync_Fault_RejectsNavigationAndPreservesOriginalError()
    {
        // Arrange
        var failure = new FormatException();
        var started = new TaskCompletionSource<Task>(TaskCreationOptions.RunContinuationsAsynchronously);
        var command = new SectionLeaveCommand(r => started.SetResult(r.DecideAsync(_ => throw failure)));
        await using var f = new PageLeaveCommandFixture(command);
        await f.Section.PushAsync(f.Editor).WaitAsync(_timeout);

        // Act
        var back = f.Session.Navigation.GoBackAsync();
        var decision = await started.Task.WaitAsync(_timeout);

        // Assert
        Func<Task> wait = () => decision.WaitAsync(_timeout);
        (await wait.Should().ThrowAsync<FormatException>()).Which.Should().BeSameAs(failure);
        (await back.WaitAsync(_timeout)).Should().Be(NavigationResult.Rejected);
        f.Section.CurrentPage.Should().BeSameAs(f.Editor);
    }

    [AvaloniaFact]
    public async Task DecideAsync_CancelledTransition_CancelsTheCheckAndKeepsThePage()
    {
        // Arrange
        using var cancel = new CancellationTokenSource();
        var pending = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var started = new TaskCompletionSource<Task>(TaskCreationOptions.RunContinuationsAsynchronously);
        var command = new SectionLeaveCommand(r => started.SetResult(r.DecideAsync(pending.Task.WaitAsync)));
        await using var f = new PageLeaveCommandFixture(command);
        await f.Section.PushAsync(f.Editor).WaitAsync(_timeout);

        // Act
        var back = f.Session.Navigation.GoBackAsync(cancel.Token);
        var decision = await started.Task.WaitAsync(_timeout);
        await cancel.CancelAsync();

        // Assert
        Func<Task> wait = () => decision.WaitAsync(_timeout);
        await wait.Should().ThrowAsync<OperationCanceledException>();
        await FluentActions.Awaiting(() => back.WaitAsync(_timeout)).Should().ThrowAsync<OperationCanceledException>();
        f.Section.CurrentPage.Should().BeSameAs(f.Editor);
    }
}

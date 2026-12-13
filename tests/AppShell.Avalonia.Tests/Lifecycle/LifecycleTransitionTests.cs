namespace AppShell.Avalonia.Tests.Lifecycle;

using AwesomeAssertions;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Threading;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Lifecycle;
using global::AppShell.Avalonia.Navigation.Session;
using global::AppShell.Avalonia.Tests.Navigation.Pages.Support;

public sealed class LifecycleTransitionTests
{
    [AvaloniaFact]
    public async Task Reattach_AfterSessionChangedWhileDetached_PreservesPageOwner()
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        await using var next = new AppShellSession();
        var life = new ShellLifecycle();
        AppShell.SetLifecycle(fixture.Section.CurrentPage!, life);

        // Act
        fixture.Host.Content = null;
        life.IsActive.Should().BeFalse();
        fixture.Shell.Session = next;
        fixture.Host.Content = fixture.Shell;

        // Assert
        life.IsActive.Should().BeTrue();
        await fixture.Session.DisposeAsync();
        life.IsRemoved.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task RestartDuringCancellation_WaitsForEligibilityToReturn()
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        var life = new ShellLifecycle();
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var attempts = 0;
        var operation = LifecycleOperation.WhileActive(_ => ++attempts == 1 ? gate.Task : Task.CompletedTask);
        life.Add(operation);
        AppShell.SetLifecycle(fixture.Section, life);

        // Act
        fixture.Shell.SelectedIndex = 1;
        var next = operation.RestartAsync();
        gate.SetResult();
        await Dispatcher.UIThread.InvokeAsync(static () => { }, DispatcherPriority.Background);

        // Assert
        next.IsCompleted.Should().BeFalse();
        fixture.Shell.SelectedIndex = 0;
        await next.WaitAsync(PageScopeNavigationFixture.Timeout);
        attempts.Should().Be(2);
    }
}

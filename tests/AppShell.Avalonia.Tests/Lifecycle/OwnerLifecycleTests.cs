namespace AppShell.Avalonia.Tests.Lifecycle;

using AwesomeAssertions;
using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Lifecycle;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Tests.Navigation.Pages.Support;

public sealed class OwnerLifecycleTests
{
    [AvaloniaFact]
    public async Task SwitchSection_OnceSurvivesButCurrentAndActiveRestart()
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        var life = new ShellLifecycle();
        var once = new List<CancellationToken>();
        var active = new List<CancellationToken>();
        var current = new List<CancellationToken>();
        life.Once(token => HoldAsync(once, token));
        life.WhileActive(token => HoldAsync(active, token));
        life.WhileCurrent(token => HoldAsync(current, token));
        once.Should().BeEmpty();

        // Act
        AppShell.SetLifecycle(fixture.Section.CurrentPage!, life);
        fixture.Shell.SelectedIndex = 1;

        // Assert
        once.Single().IsCancellationRequested.Should().BeFalse();
        active.Single().IsCancellationRequested.Should().BeTrue();
        current.Single().IsCancellationRequested.Should().BeTrue();
        fixture.Shell.SelectedIndex = 0;
        await Task.Yield();
        once.Should().HaveCount(1);
        active.Should().HaveCount(2);
        current.Should().HaveCount(2);
    }

    [AvaloniaFact]
    public async Task PushAndBack_LeavesSectionRunningAndResumesParent()
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        var parent = new ShellLifecycle();
        var section = new ShellLifecycle();
        var child = new ShellLifecycle();
        var calls = new List<string>();
        parent.WhileActive(_ => Record("parent"));
        section.WhileActive(_ => Record("section"));
        child.Once(_ => Record("child"));
        var next = new ContentPage();
        AppShell.SetLifecycle(next, child);
        AppShell.SetLifecycle(fixture.Section, section);
        AppShell.SetLifecycle(fixture.Section.CurrentPage!, parent);

        // Act
        await fixture.Session.Navigation.PushAsync(new ShellPageRequest(next));
        await fixture.Session.Navigation.GoBackAsync();

        // Assert
        calls.Should().Equal("section", "parent", "child", "parent");
        child.IsRemoved.Should().BeTrue();
        parent.IsActive.Should().BeTrue();

        Task Record(string value)
        {
            calls.Add(value);
            return Task.CompletedTask;
        }
    }

    [AvaloniaFact]
    public async Task RejectedNavigation_PreservesCurrentRun()
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        var guarded = new ContentPage();
        var calls = new List<CancellationToken>();
        var life = new ShellLifecycle();
        life.WhileActive(token => HoldAsync(calls, token));
        AppShell.SetLifecycle(guarded, life);
        await fixture.Session.Navigation.PushAsync(new ShellPageRequest(_ => ValueTask.FromResult(
            new ShellPageContent(guarded, CanLeaveAsync: static _ => ValueTask.FromResult(false)))));

        // Act
        var result = await fixture.Session.Navigation.GoBackAsync();

        // Assert
        result.Should().Be(NavigationResult.Rejected);
        calls.Single().IsCancellationRequested.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task Dialog_OnlyStopsOperationWithModalPolicy()
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        var life = new ShellLifecycle();
        var active = new List<CancellationToken>();
        var scanner = new List<CancellationToken>();
        life.WhileActive(token => HoldAsync(active, token));
        life.Run(token => HoldAsync(scanner, token), state => state.IsActive && !state.HasModalOverlay);
        AppShell.SetLifecycle(fixture.Section.CurrentPage!, life);

        // Act
        var confirmation = fixture.Session.Dialogs.ConfirmAsync("Stay?");
        global::Avalonia.Threading.Dispatcher.UIThread.RunJobs();

        // Assert
        active.Single().IsCancellationRequested.Should().BeFalse();
        scanner.Single().IsCancellationRequested.Should().BeTrue();
        await fixture.Session.Navigation.GoBackAsync();
        await confirmation.WaitAsync(PageScopeNavigationFixture.Timeout);
        scanner.Should().HaveCount(2);
    }

    [AvaloniaFact]
    public async Task Pop_CancelsImmediatelyAndDrainsBeforeScopeDisposal()
    {
        // Arrange
        var page = new RegisteredPage(new object());
        var scope = new TrackingServiceScope(new PageProvider(page));
        await using var fixture = new PageScopeNavigationFixture(pageScopeFactory: new ScopeFactory(scope));
        var life = new ShellLifecycle();
        var stop = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        CancellationToken observed = default;
        life.Once(token =>
        {
            observed = token;
            return stop.Task;
        });
        AppShell.SetLifecycle(page, life);
        await fixture.Session.Navigation.PushAsync<RegisteredPage>();

        // Act
        try
        {
            await fixture.Session.Navigation.GoBackAsync().WaitAsync(PageScopeNavigationFixture.Timeout);

            // Assert
            observed.IsCancellationRequested.Should().BeTrue();
            scope.DisposeCount.Should().Be(0);
        }
        finally
        {
            stop.TrySetResult();
        }

        await fixture.Session.WhenPagesReleasedAsync().WaitAsync(PageScopeNavigationFixture.Timeout);
        scope.DisposeCount.Should().Be(1);
    }

    [AvaloniaFact]
    public async Task NativeModal_CoversOnlyPageAndIsReleasedOnPop()
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        var life = new ShellLifecycle();
        var modal = new ContentPage();
        var modalLife = new ShellLifecycle();
        AppShell.SetLifecycle(modal, modalLife);
        AppShell.SetLifecycle(fixture.Section.CurrentPage!, life);

        // Act
        await fixture.Section.PushModalAsync(modal);

        // Assert
        life.IsCurrent.Should().BeFalse();
        modalLife.IsActive.Should().BeTrue();
        await fixture.Section.PopModalAsync();
        life.IsCurrent.Should().BeTrue();
        modalLife.IsRemoved.Should().BeTrue();
    }

    [AvaloniaFact]
    public async Task WindowClose_StopsOnlyItsOwnOperations()
    {
        // Arrange
        await using var first = new PageScopeNavigationFixture();
        await using var second = new PageScopeNavigationFixture();
        var a = new ShellLifecycle();
        var b = new ShellLifecycle();
        AppShell.SetLifecycle(first.Section, a);
        AppShell.SetLifecycle(second.Section, b);

        // Act
        first.Window.Close();

        // Assert
        a.IsRemoved.Should().BeTrue();
        b.IsActive.Should().BeTrue();
    }

    private static Task HoldAsync(List<CancellationToken> calls, CancellationToken token)
    {
        calls.Add(token);
        return Task.Delay(Timeout.Infinite, token);
    }
}

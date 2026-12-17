namespace AppShell.Avalonia.Tests.Navigation.Pages;

using global::Avalonia.Headless.XUnit;
using AwesomeAssertions;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Tests.Navigation.Pages.Support;

public sealed class PopToTests
{
    [AvaloniaFact]
    public async Task GetCurrentPageScope_SharesThePageIdentityAndHonorsCancellation()
    {
        // Arrange
        await using var f = new PageScopeNavigationFixture();
        var nav = f.Session.Navigation;
        var timeout = PageScopeNavigationFixture.Timeout;
        using var cancelled = new CancellationTokenSource();
        cancelled.Cancel();

        // Act
        var root = await nav.GetCurrentPageScopeAsync().WaitAsync(timeout);
        Func<Task> read = () => nav.GetCurrentPageScopeAsync(cancelled.Token).WaitAsync(timeout);

        // Assert
        root.Should().BeSameAs(f.RootScope);
        await read.Should().ThrowAsync<OperationCanceledException>();
        (await nav.GetCurrentPageScopeAsync().WaitAsync(timeout)).Should().BeSameAs(root);
    }

    [AvaloniaFact]
    public async Task PopTo_MatchesPageInstanceAndReleasesRemovedPages()
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        const string SharedContent = "same content";
        await fixture.Session.Navigation.PushAsync(new ShellPageRequest(SharedContent));
        var target = (await fixture.Session.Navigation.GetCurrentPageScopeAsync())!;
        var targetPage = fixture.Section.CurrentPage;
        var released = new PageScopeNavigationTrackingLifetime();
        await fixture.Session.Navigation.PushAsync(new ShellPageRequest(_ => ValueTask.FromResult(
            new ShellPageContent(SharedContent, Lifetime: released))));
        var duplicate = (await fixture.Session.Navigation.GetCurrentPageScopeAsync())!;
        await fixture.Session.Navigation.PushAsync(new ShellPageRequest("last page"));

        // Act
        var result = await fixture.Session.Navigation.PopToAsync(target);
        await fixture.Session.WhenPagesReleasedAsync();

        // Assert
        result.Should().Be(NavigationResult.Completed);
        fixture.Section.CurrentPage.Should().BeSameAs(targetPage);
        fixture.Section.NavigationStack.Should().HaveCount(2);
        released.Released.Should().BeTrue();
        (await fixture.Session.Navigation.PopToAsync(duplicate)).Should().Be(NavigationResult.UnknownPage);
    }

    [AvaloniaFact]
    public async Task PopTo_RejectsNavigationWhenTheActivePageVetoesIt()
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        await fixture.Session.Navigation.PushAsync(new ShellPageRequest(_ => ValueTask.FromResult(
            new ShellPageContent("guarded page", CanLeaveAsync: static _ => ValueTask.FromResult(false)))));
        var active = fixture.Section.CurrentPage;

        // Act
        var result = await fixture.Session.Navigation.PopToAsync(fixture.RootScope);

        // Assert
        result.Should().Be(NavigationResult.Rejected);
        fixture.Section.CurrentPage.Should().BeSameAs(active);
    }

    [AvaloniaFact]
    public async Task PopTo_CancellationDuringFactoryGuardLeavesTheStackIntact()
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var permit = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        await fixture.Session.Navigation.PushAsync(new ShellPageRequest(_ => ValueTask.FromResult(
            new ShellPageContent("guarded editor", CanLeaveAsync: _ =>
            {
                entered.TrySetResult();
                return new ValueTask<bool>(permit.Task);
            }))));
        using var cancellation = new CancellationTokenSource();
        var active = fixture.Section.CurrentPage;

        // Act
        var popping = fixture.Session.Navigation.PopToAsync(fixture.RootScope, cancellation.Token);
        try
        {
            await entered.Task.WaitAsync(PageScopeNavigationFixture.Timeout);
            cancellation.Cancel();
        }
        finally
        {
            permit.TrySetResult(true);
        }

        // Assert
        Func<Task> complete = async () => await popping.WaitAsync(PageScopeNavigationFixture.Timeout);
        await complete.Should().ThrowAsync<OperationCanceledException>();
        fixture.Section.CurrentPage.Should().BeSameAs(active);
        fixture.Section.NavigationStack.Should().HaveCount(2);
    }
}

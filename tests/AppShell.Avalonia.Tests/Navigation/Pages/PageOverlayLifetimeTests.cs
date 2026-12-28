namespace AppShell.Avalonia.Tests.Navigation.Pages;

using global::Avalonia.Headless.XUnit;
using global::Avalonia.Threading;
using AwesomeAssertions;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Lifecycle;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Sections;
using global::AppShell.Avalonia.Overlays.Results;
using global::AppShell.Avalonia.Tests.Navigation.Pages.Support;

public sealed class PageOverlayLifetimeTests
{
    [AvaloniaFact]
    public async Task SwitchSection_ActiveToastEndsWhileSessionAndPageStayAlive()
    {
        await using var fixture = new PageScopeNavigationFixture();
        var page = fixture.Section.CurrentPage!;
        var lifecycle = new ShellLifecycle();
        var global = fixture.Session.Toasts.ShowAsync("window", TimeSpan.FromMinutes(1));
        var actions = fixture.RootScope.Toasts;
        var ended = new TaskCompletionSource<OverlayDismissal>(TaskCreationOptions.RunContinuationsAsynchronously);
        lifecycle.WhileActive(async token =>
        {
            var result = await actions.ShowAsync<string, bool>(
                "page action", static context => context.Input, cancellationToken: token);
            ended.TrySetResult(Assert.IsType<OverlayResult<bool>.Closed>(result).Reason);
        });
        AppShell.SetLifecycle(page, lifecycle);
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(2, fixture.Host.Toasts.Count);

        fixture.Shell.SelectedIndex = 1;

        Assert.Equal(OverlayDismissal.Cancelled, await ended.Task.WaitAsync(PageScopeNavigationFixture.Timeout));
        Assert.Same(page, fixture.Section.CurrentPage);
        Assert.False(global.IsCompleted);
        Assert.Equal("window", Assert.Single(fixture.Host.Toasts).Content);
    }

    [AvaloniaFact]
    public async Task PageScope_ClosesQueuedAndVisibleOverlaysWhenPageIsRemoved()
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        await fixture.Session.Navigation.PushAsync(new ShellPageRequest("editor"));
        var owner = (await fixture.Session.Navigation.GetCurrentPageScopeAsync())!;
        var sessionDialog =
            fixture.Session.Dialogs.ShowAsync<string, bool>("session dialog", static context => context.Input);
        var pageDialog = owner.Dialogs.ShowAsync<string, bool>("page dialog", static context => context.Input);
        var pageToast = owner.Toasts.ShowAsync<string, bool>("page toast", static context => context.Input);
        Dispatcher.UIThread.RunJobs();
        fixture.Host.Dialog!.Content.Should().Be("session dialog");
        fixture.Host.Toasts.Should().ContainSingle().Which.Content.Should().Be("page toast");

        // Act
        var root = fixture.RootScope;
        var result = await fixture.Session.Navigation.PopToAsync(root);

        // Assert
        result.Should().Be(NavigationResult.Completed);
        (await pageDialog.WaitAsync(PageScopeNavigationFixture.Timeout)).Should()
            .Be(new OverlayResult<bool>.Closed(OverlayDismissal.OwnerClosed));
        (await pageToast.WaitAsync(PageScopeNavigationFixture.Timeout)).Should()
            .Be(new OverlayResult<bool>.Closed(OverlayDismissal.OwnerClosed));
        sessionDialog.IsCompleted.Should().BeFalse();
        fixture.Host.Dialog!.Content.Should().Be("session dialog");
        fixture.Host.Toasts.Should().BeEmpty();

        var late = await owner.Dialogs.ShowAsync<int, bool>(1,
            static _ => throw new InvalidOperationException()).WaitAsync(PageScopeNavigationFixture.Timeout);
        late.Should().Be(new OverlayResult<bool>.Closed(OverlayDismissal.OwnerClosed));
    }

    [AvaloniaFact]
    public async Task PageScope_RemainsOpenWhenItsSectionIsHidden()
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        var owner = fixture.RootScope;
        var toast = owner.Toasts.ShowAsync<string, bool>("page toast", static context => context.Input);
        Dispatcher.UIThread.RunJobs();

        // Act
        var result = await fixture.Session.Navigation.SelectSectionAsync(new ShellSectionId("other"));

        // Assert
        result.Should().Be(NavigationResult.Completed);
        toast.IsCompleted.Should().BeFalse();
        fixture.Host.Toasts.Should().ContainSingle().Which.Content.Should().Be("page toast");
    }
}

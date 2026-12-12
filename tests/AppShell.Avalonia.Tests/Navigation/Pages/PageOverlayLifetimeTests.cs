namespace AppShell.Avalonia.Tests.Navigation.Pages;

using global::Avalonia.Headless.XUnit;
using global::Avalonia.Threading;
using AwesomeAssertions;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Sections;
using global::AppShell.Avalonia.Overlays.Results;
using global::AppShell.Avalonia.Tests.Navigation.Pages.Support;

public sealed class PageOverlayLifetimeTests
{
    [AvaloniaFact]
    public async Task PageScope_ClosesQueuedAndVisibleOverlaysWhenPageIsRemoved()
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        await fixture.Session.Navigation.PushAsync(new ShellPageRequest("editor"));
        var owner = (await fixture.Session.StackNavigation.GetCurrentPageAsync())!;
        var sessionDialog =
            fixture.Session.Dialogs.ShowAsync<string, bool>("session dialog", static context => context.Input);
        var pageDialog = owner.Dialogs.ShowAsync<string, bool>("page dialog", static context => context.Input);
        var pageToast = owner.Toasts.ShowAsync<string, bool>("page toast", static context => context.Input);
        Dispatcher.UIThread.RunJobs();
        fixture.Host.Dialog!.Content.Should().Be("session dialog");
        fixture.Host.Toasts.Should().ContainSingle().Which.Content.Should().Be("page toast");

        // Act
        var root = fixture.RootScope;
        var result = await fixture.Session.StackNavigation.PopToAsync(root);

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

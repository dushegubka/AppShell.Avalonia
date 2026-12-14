namespace AppShell.Avalonia.Tests.Navigation.Regions;

using AwesomeAssertions;
using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Regions;
using global::AppShell.Avalonia.Tests.Navigation.Pages.Support;
using global::AppShell.Avalonia.Lifecycle;
using global::AppShell.Avalonia.Navigation.Sections;

public sealed class RegionOwnershipTests
{
    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ReplaceParent_DraftGuard_ValidatesHiddenChildrenBeforeChangingEitherStack(bool allow)
    {
        // Arrange
        await using var f = new RegionFixture();
        var owner = f.Window.Section.CurrentPage;
        var draft = new ContentPage();
        var lifetime = new PageScopeNavigationTrackingLifetime();
        await f.Reader.PushAsync(new ShellPageRequest(_ => ValueTask.FromResult(
            new ShellPageContent(draft, Lifetime: lifetime)))).WaitAsync(RegionFixture.Timeout);
        var attachment = new ContentPage();
        await f.Reader.PushAsync(new ShellPageRequest(attachment));
        var calls = 0;
        AppShell.SetCanLeaveCommand(draft, new SectionLeaveCommand(request =>
        {
            calls++;
            if (allow)
            {
                request.Allow();
            }
            else
            {
                request.Deny();
            }
        }));
        var next = new ContentPage();

        // Act
        var result = await f.Root.ReplaceStackAsync(new ShellPageRequest(next)).WaitAsync(RegionFixture.Timeout);
        await f.Window.Session.WhenPagesReleasedAsync().WaitAsync(RegionFixture.Timeout);

        // Assert
        calls.Should().Be(1);
        result.Should().Be(allow ? NavigationResult.Completed : NavigationResult.Rejected);
        f.Window.Section.CurrentPage.Should().BeSameAs(allow ? next : owner);
        lifetime.Released.Should().Be(allow);
        if (!allow)
        {
            f.Host.NavigationStack.Should().Equal(draft, attachment);
        }
    }

    [AvaloniaFact]
    public async Task Back_ChildVeto_StopsParentPopAndDoesNotRunParentCommand()
    {
        // Arrange
        await using var f = new RegionFixture();
        var child = new NavigationRegion();
        var childHost = new NavigationPage { PageTransition = null };
        AppShell.SetRegion(childHost, child);
        AppShell.SetClearRootOnBack(childHost, true);
        var parent = new ContentPage { Content = new Grid { Children = { childHost } } };
        await f.Root.PushAsync(new ShellPageRequest(parent)).WaitAsync(RegionFixture.Timeout);
        var editor = new ContentPage();
        await child.PushAsync(new ShellPageRequest(editor)).WaitAsync(RegionFixture.Timeout);
        AppShell.SetCanLeaveCommand(editor, new SectionLeaveCommand(request => request.Deny()));

        // Act
        var outcome = await f.Root.GoBackAsync().WaitAsync(RegionFixture.Timeout);

        // Assert
        outcome.Should().Be(NavigationResult.Rejected);
        f.Window.Section.CurrentPage.Should().BeSameAs(parent);
        childHost.CurrentPage.Should().BeSameAs(editor);
    }

    [AvaloniaFact]
    public async Task SwitchSection_MultipleVisibleRegions_RetainsPagesAndIndependentLifecycles()
    {
        // Arrange
        await using var f = new RegionFixture();
        var second = new NavigationRegion();
        f.Mount(second, new NavigationPage { PageTransition = null });
        var a = new ShellLifecycle();
        var b = new ShellLifecycle();
        var firstPage = new ContentPage();
        var secondPage = new ContentPage();
        AppShell.SetLifecycle(firstPage, a);
        AppShell.SetLifecycle(secondPage, b);
        await f.Reader.PushAsync(new ShellPageRequest(firstPage)).WaitAsync(RegionFixture.Timeout);
        await second.PushAsync(new ShellPageRequest(secondPage)).WaitAsync(RegionFixture.Timeout);
        a.IsActive.Should().BeTrue();
        b.IsActive.Should().BeTrue();

        // Act
        await f.Root.SelectSectionAsync(new ShellSectionId("other")).WaitAsync(RegionFixture.Timeout);

        // Assert
        a.IsActive.Should().BeFalse();
        b.IsActive.Should().BeFalse();
        a.IsRemoved.Should().BeFalse();
        await f.Root.SelectSectionAsync(new ShellSectionId("main")).WaitAsync(RegionFixture.Timeout);
        a.IsActive.Should().BeTrue();
        b.IsActive.Should().BeTrue();
        f.Host.CurrentPage.Should().BeSameAs(firstPage);
    }

    [AvaloniaFact]
    public async Task Back_SeparateWindows_ContrastingRootsStayIsolated()
    {
        // Arrange
        await using var first = new RegionFixture();
        await using var second = new RegionFixture();
        AppShell.SetClearRootOnBack(first.Host, true);
        await first.Reader.PushAsync(new ShellPageRequest("one")).WaitAsync(RegionFixture.Timeout);
        await second.Reader.PushAsync(new ShellPageRequest("two")).WaitAsync(RegionFixture.Timeout);

        // Act
        var result = await first.Root.GoBackAsync().WaitAsync(RegionFixture.Timeout);

        // Assert
        result.Should().Be(NavigationResult.Completed);
        first.Host.StackDepth.Should().Be(0);
        second.Reader.Current.CurrentContent.Should().Be("two");
        second.Root.CanGoBack.Should().BeFalse();
        first.Reader.Root.Should().NotBeSameAs(second.Reader.Root);
    }
}

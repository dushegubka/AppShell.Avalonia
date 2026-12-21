namespace AppShell.Avalonia.Tests.Navigation.Pages;

using AwesomeAssertions;
using global::Avalonia.Headless.XUnit;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Sections;
using global::AppShell.Avalonia.Tests.Lifetimes;
using global::AppShell.Avalonia.Tests.Navigation.Pages.Support;
using global::AppShell.Avalonia.Tests.Navigation.Regions;

public sealed class ForwardLifetimeTests
{
    private static readonly TimeSpan _timeout = TimeSpan.FromSeconds(6);

    [AvaloniaFact]
    public async Task Modal_BlocksForwardWithoutConsumingHistory()
    {
        // Arrange
        await using var f = new PageScopeNavigationFixture();
        f.Section.ForwardLimit = 1;
        var nav = f.Session.Navigation;
        await nav.PushAsync(AppShellPages.RegionMessage, 1).WaitAsync(_timeout);
        await nav.GoBackAsync().WaitAsync(_timeout);

        // Act
        await f.Section.PushModalAsync(new global::Avalonia.Controls.ContentPage(), null).WaitAsync(_timeout);

        // Assert
        nav.CanGoForward.Should().BeFalse();
        (await nav.GoForwardAsync().WaitAsync(_timeout)).Should().Be(NavigationResult.Rejected);
        await f.Section.PopModalAsync(null).WaitAsync(_timeout);
        nav.CanGoForward.Should().BeTrue();
    }

    [AvaloniaFact]
    public async Task Forward_KeyedPage_RemainsReusable()
    {
        // Arrange
        await using var f = new PageScopeNavigationFixture();
        f.Section.ForwardLimit = 3;
        var nav = f.Session.Navigation;
        var options = PageOptions.ReuseExisting(10);
        await nav.PushAsync(AppShellPages.RegionMessage, 10, options).WaitAsync(_timeout);
        await nav.GoBackAsync().WaitAsync(_timeout);
        await nav.GoForwardAsync().WaitAsync(_timeout);
        var existing = f.Section.CurrentPage;

        // Act
        await nav.PushAsync(AppShellPages.RegionMessage, 10, options).WaitAsync(_timeout);

        // Assert
        f.Section.CurrentPage.Should().BeSameAs(existing);
        f.Section.StackDepth.Should().Be(2);
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Reset_ClearsForwardEvenIfAlreadyAtRoot(bool active)
    {
        // Arrange
        await using var f = new PageScopeNavigationFixture();
        f.Section.ForwardLimit = 3;
        var nav = f.Session.Navigation;
        await nav.PushAsync(AppShellPages.RegionMessage, 10).WaitAsync(_timeout);
        await nav.GoBackAsync().WaitAsync(_timeout);
        if (!active)
        {
            await nav.SelectSectionAsync(new ShellSectionId("other")).WaitAsync(_timeout);
        }

        // Act
        await nav.ResetSectionAsync(new ShellSectionId("main")).WaitAsync(_timeout);
        await nav.SelectSectionAsync(new ShellSectionId("main")).WaitAsync(_timeout);

        // Assert
        nav.CanGoForward.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task PopTo_ReplaysInOrderAfterSwitchingTabs_WithoutRetainingPages()
    {
        // Arrange
        await using var f = new PageScopeNavigationFixture();
        f.Section.ForwardLimit = 3;
        var probe = new CollectionProbe();
        var nav = f.Session.Navigation;
        await PushAndPopAsync(f, probe).WaitAsync(_timeout);
        await probe.VerifyReleasedAsync();

        // Act
        await nav.SelectSectionAsync(new ShellSectionId("other")).WaitAsync(_timeout);
        nav.CanGoForward.Should().BeFalse();
        await nav.SelectSectionAsync(new ShellSectionId("main")).WaitAsync(_timeout);

        // Assert
        for (var i = 1; i <= 3; i++)
        {
            (await nav.GoForwardAsync().WaitAsync(_timeout)).Should().Be(NavigationResult.Completed);
            f.Section.CurrentPage!.DataContext.Should().BeOfType<RegionMessageViewModel>().Which.Number.Should().Be(i);
        }

        nav.CanGoForward.Should().BeFalse();
    }

    private static async Task PushAndPopAsync(PageScopeNavigationFixture f, CollectionProbe probe)
    {
        var nav = f.Session.Navigation;
        for (var i = 1; i <= 3; i++)
        {
            await nav.PushAsync(AppShellPages.RegionMessage, i);
            probe.Watch(f.Section.CurrentPage!);
            probe.Watch(f.Section.CurrentPage!.DataContext!);
        }

        (await nav.PopToAsync(f.RootScope)).Should().Be(NavigationResult.Completed);
        await f.Session.WhenPagesReleasedAsync();
        f.Window.UpdateLayout();
    }

    [AvaloniaFact]
    public async Task UnreproduciblePage_DoesNotJumpOverGap()
    {
        // Arrange
        await using var f = new PageScopeNavigationFixture();
        f.Section.ForwardLimit = 4;
        var nav = f.Session.Navigation;
        await nav.PushAsync(AppShellPages.RegionMessage, 1).WaitAsync(_timeout);
        await nav.PushAsync(new ShellPageRequest("private")).WaitAsync(_timeout);
        await nav.PushAsync(AppShellPages.RegionMessage, 3).WaitAsync(_timeout);

        // Act
        await nav.PopToAsync(f.RootScope).WaitAsync(_timeout);
        await nav.GoForwardAsync().WaitAsync(_timeout);

        // Assert
        f.Section.CurrentPage!.DataContext.Should().BeOfType<RegionMessageViewModel>().Which.Number.Should().Be(1);
        nav.CanGoForward.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task RejectedForward_KeepsStepForRetry()
    {
        // Arrange
        await using var f = new PageScopeNavigationFixture();
        f.Section.ForwardLimit = 2;
        var allow = true;
        var nav = f.Session.Navigation;
        await nav.PushAsync(new ShellPageRequest(new ShellPageContent("guard",
            CanLeaveAsync: _ => ValueTask.FromResult(allow)))).WaitAsync(_timeout);
        await nav.PushAsync(AppShellPages.RegionMessage, 7).WaitAsync(_timeout);
        await nav.GoBackAsync().WaitAsync(_timeout);
        allow = false;

        // Act
        var rejected = await nav.GoForwardAsync().WaitAsync(_timeout);

        // Assert
        rejected.Should().Be(NavigationResult.Rejected);
        nav.CanGoForward.Should().BeTrue();
        nav.Current.CurrentContent.Should().Be("guard");
        allow = true;
        (await nav.GoForwardAsync().WaitAsync(_timeout)).Should().Be(NavigationResult.Completed);
        nav.CanGoForward.Should().BeFalse();
    }
}

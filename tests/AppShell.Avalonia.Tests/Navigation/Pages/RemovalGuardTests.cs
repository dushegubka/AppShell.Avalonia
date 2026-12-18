namespace AppShell.Avalonia.Tests.Navigation.Pages;

using AwesomeAssertions;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Controls;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Regions;
using global::AppShell.Avalonia.Navigation.Sections;
using global::AppShell.Avalonia.Tests.Navigation.Pages.Support;

public sealed class RemovalGuardTests
{
    private static readonly TimeSpan _timeout = TimeSpan.FromSeconds(5);

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task AllowedBulkRemoval_ChecksEachRemovedPageOnceFromTop(bool reset)
    {
        // Arrange
        await using var f = new PageScopeNavigationFixture();
        var nav = f.Session.Navigation;
        var order = new List<int>();
        for (var index = 0; index < 3; index++)
        {
            var id = index;
            await nav.PushAsync(new ShellPageContent(id, CanLeaveAsync: _ =>
            {
                order.Add(id);
                return ValueTask.FromResult(true);
            })).WaitAsync(_timeout);
        }

        order.Clear();

        // Act
        var operation = reset ? nav.ResetSectionAsync(new ShellSectionId("main")) : nav.PopToAsync(f.RootScope);

        // Assert
        (await operation.WaitAsync(_timeout)).Should().Be(NavigationResult.Completed);
        order.Should().Equal(2, 1, 0);
        f.Section.StackDepth.Should().Be(1);
    }

    [AvaloniaTheory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public async Task RemovingRange_HiddenDraftRefuses_LeavesStackIntact(bool reset, bool reuse)
    {
        // Arrange
        await using var f = new PageScopeNavigationFixture();
        var nav = f.Session.Navigation;
        var start = new ShellPageRequest("start") { Options = PageOptions.ReuseExisting(1) };
        await nav.PushAsync(start).WaitAsync(_timeout);
        var dirty = false;
        var resource = new PageScopeNavigationTrackingLifetime();
        await nav.PushAsync(new ShellPageContent("edit", Lifetime: resource,
            CanLeaveAsync: _ => ValueTask.FromResult(!dirty))).WaitAsync(_timeout);
        await nav.PushAsync(new ShellPageRequest("preview")).WaitAsync(_timeout);
        var before = f.Section.NavigationStack.ToArray();
        dirty = true;

        // Act
        var operation = reset ? nav.ResetSectionAsync(new ShellSectionId("main"))
            : reuse ? nav.PushAsync(start) : nav.PopToAsync(f.RootScope);

        // Assert
        (await operation.WaitAsync(_timeout)).Should().Be(NavigationResult.Rejected);
        f.Section.NavigationStack.Should().Equal(before);
        resource.Released.Should().BeFalse();
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Reset_InactiveRegion_RespectsDraftAndDoesNotSelectSection(bool allow)
    {
        // Arrange
        await using var f = new PageScopeNavigationFixture();
        var nav = f.Session.Navigation;
        var reader = new NavigationRegion();
        var host = new NavigationPage { PageTransition = null };
        AppShell.SetRegion(host, reader);
        var owner = new ContentPage { Content = new Grid { Children = { host } } };
        await nav.PushAsync(new ShellPageRequest(owner)).WaitAsync(_timeout);
        f.Window.UpdateLayout();
        var checks = 0;
        await reader.PushAsync(new ShellPageContent("draft", CanLeaveAsync: _ =>
        {
            checks++;
            return ValueTask.FromResult(allow);
        })).WaitAsync(_timeout);
        await nav.SelectSectionAsync(new ShellSectionId("other")).WaitAsync(_timeout);

        // Act
        var result = await nav.ResetSectionAsync(new ShellSectionId("main")).WaitAsync(_timeout);

        // Assert
        result.Should().Be(allow ? NavigationResult.Completed : NavigationResult.Rejected);
        checks.Should().Be(1);
        f.Section.StackDepth.Should().Be(allow ? 1 : 2);
        f.Shell.SelectedSection.Should().BeSameAs(f.OtherSection);
    }
}

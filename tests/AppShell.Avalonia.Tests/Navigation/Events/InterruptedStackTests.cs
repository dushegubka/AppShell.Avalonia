namespace AppShell.Avalonia.Tests.Navigation.Events;

using AwesomeAssertions;
using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Events;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Sections;
using global::AppShell.Avalonia.Tests.Navigation.Pages.Support;

public sealed class InterruptedStackTests
{
    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task PopToRoot_FailureDuringCallbacks_ReportsEveryRemovedPageOnce(bool failAtTop)
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        var lower = new ContentPage();
        var upper = new ContentPage();
        await fixture.Session.Navigation.PushAsync(new ShellPageRequest(lower)
        {
            Options = new PageOptions { Key = new ShellPageKey(1) }
        });
        await fixture.Session.Navigation.PushAsync(new ShellPageRequest(upper)
        {
            Options = new PageOptions { Key = new ShellPageKey(2) }
        });
        var changes = new List<PagePopped>();
        using var sub = fixture.Session.NavigationEvents.Subscribe<PagePopped>(changes.Add);
        (failAtTop ? upper : lower).NavigatedFrom += (_, _) => throw new FormatException();
        var navigation = fixture.Session.Navigation;

        // Act
        Func<Task> reset = () => navigation.ResetSectionAsync(new ShellSectionId("main"));

        // Assert
        await reset.Should().ThrowAsync<FormatException>();
        fixture.Section.StackDepth.Should().Be(1);
        changes.Select(change => change.Removed.Key?.Value).Should().Equal(2, 1);
    }

    [AvaloniaFact]
    public async Task NativeInsertAfterRemoval_DoesNotInheritTheOldKey()
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        var events = new List<PageRemoved>();
        var section = fixture.Section;
        var page = new ContentPage();
        using var sub = fixture.Session.NavigationEvents.Subscribe<PageRemoved>(events.Add);
        await fixture.Session.Navigation.PushAsync(new ShellPageRequest(page)
        {
            Options = new PageOptions { Key = new ShellPageKey(7) }
        });
        await section.PushAsync(new ContentPage());

        // Act
        section.RemovePage(page);
        section.InsertPage(page, section.CurrentPage!);
        section.RemovePage(page);

        // Assert
        events.Should().HaveCount(2);
        events[0].Removed.Key.Should().Be(new ShellPageKey(7));
        events[1].Removed.Key.Should().BeNull();
    }
}

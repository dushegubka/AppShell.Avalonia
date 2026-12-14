namespace AppShell.Avalonia.Tests.Navigation.Pages;

using AwesomeAssertions;
using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Events;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Tests.Navigation.Pages.Support;

public sealed class StackPublicationTests
{
    [AvaloniaTheory]
    [InlineData(2)]
    [InlineData(64)]
    [InlineData(256)]
    public async Task ReplaceStack_LongHistory_PublishesFinalSnapshotAndEveryRemoval(int depth)
    {
        // Arrange
        await using var f = new PageScopeNavigationFixture();
        var section = f.Section;
        var top = section.CurrentPage!;
        for (var index = 1; index < depth; index++)
        {
            section.InsertPage(new ContentPage(), top);
        }

        var changes = new List<NavigationSnapshot>();
        f.Session.Navigation.Changed += (_, snapshot) => changes.Add(snapshot);
        var removed = 0;
        using var sub = f.Session.NavigationEvents.Subscribe<PageRemoved>(_ => removed++);

        // Act
        var result = await f.Session.Navigation.ReplaceStackAsync(new ShellPageRequest("new root"))
            .WaitAsync(PageScopeNavigationFixture.Timeout);

        // Assert
        result.Should().Be(NavigationResult.Completed);
        section.StackDepth.Should().Be(1);
        removed.Should().Be(depth - 1);
        changes.Should().ContainSingle();
        changes[0].CurrentContent.Should().Be("new root");
        changes[0].CanGoBack.Should().BeFalse();
    }
}

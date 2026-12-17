namespace AppShell.Avalonia.Tests.Navigation.Events;

using AwesomeAssertions;
using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Events;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Tests.Navigation.Pages.Support;
using global::AppShell.Avalonia.Controls.Sections;

public sealed class NavigationMetadataTests
{
    [AvaloniaFact]
    public async Task PopOnly_SameInstanceGetsTheNewEntryKey()
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        var page = new ContentPage();
        var received = new List<PagePopped>();
        using var sub = fixture.Session.NavigationEvents.Subscribe<PagePopped>(received.Add);
        await fixture.Session.Navigation.PushAsync(new ShellPageRequest(page)
        {
            Options = new PageOptions { Key = new ShellPageKey(1) }
        });

        // Act
        await fixture.Section.PopAsync();
        await fixture.Section.PushAsync(page);
        await fixture.Section.PopAsync();

        // Assert
        received[0].Removed.Key.Should().Be(new ShellPageKey(1));
        received[1].Removed.Key.Should().BeNull();
    }

    [AvaloniaFact]
    public async Task FailedOnly_PreservesTheRequestedKeyBeforeScopeRelease()
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        var failures = new List<NavigationFailed>();
        using var sub = fixture.Session.NavigationEvents.Subscribe<NavigationFailed>(failures.Add);
        fixture.Section.CurrentPage!.Navigating += _ => throw new FormatException();
        var key = new ShellPageKey(12);
        var navigation = fixture.Session.Navigation;

        // Act
        Func<Task> open = () => navigation.PushAsync(new ShellPageRequest("target")
        {
            Options = new PageOptions { Key = key }
        });

        // Assert
        await open.Should().ThrowAsync<FormatException>();
        failures.Single().Target!.Value.Key.Should().Be(key);
    }

    [AvaloniaFact]
    public async Task ModalThrowsAfterCommit_PublishesTheCommittedPage()
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        var page = new ContentPage();
        page.NavigatedTo += (_, _) => throw new FormatException();
        var changes = new List<ModalPagePushed>();
        using var sub = fixture.Session.NavigationEvents.Subscribe<ModalPagePushed>(changes.Add);
        var section = fixture.Section;

        // Act
        Func<Task> open = () => section.PushModalAsync(page);

        // Assert
        await open.Should().ThrowAsync<FormatException>();
        section.ModalStack.Should().ContainSingle();
        changes.Should().ContainSingle().Which.Current.IsModal.Should().BeTrue();
    }

    [AvaloniaFact]
    public async Task ReselectWithoutSubscribers_CancelsPendingSelection()
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        var target = new ShellSection { Id = "deferred", Content = new ContentPage() };
        fixture.Shell.ActiveItem = target;

        // Act
        fixture.Shell.SelectItemCommand.Execute(fixture.Section);
        fixture.Shell.Items.Add(target);

        // Assert
        fixture.Shell.SelectedSection.Should().BeSameAs(fixture.Section);
    }
}

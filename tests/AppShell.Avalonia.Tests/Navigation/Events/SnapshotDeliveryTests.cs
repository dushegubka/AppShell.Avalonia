namespace AppShell.Avalonia.Tests.Navigation.Events;

using AwesomeAssertions;
using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Events;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Tests.Lifetimes;
using global::AppShell.Avalonia.Tests.Navigation.Pages.Support;

public sealed class SnapshotDeliveryTests
{
    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Changed_NewPageWithSameContent_DeliversDistinctSnapshot(bool emptyContent)
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        var navigator = fixture.Session.Navigation;
        var sharedModel = new object();
        var content = emptyContent ? null : sharedModel;
        await fixture.Section.PushAsync(new ContentPage { DataContext = sharedModel, Content = content })
            .WaitAsync(PageScopeNavigationFixture.Timeout);
        var first = navigator.Current;
        var events = new List<PagePushed>();
        using var subscription = fixture.Session.NavigationEvents.Subscribe<PagePushed>(events.Add);
        var changes = new List<NavigationSnapshot>();
        navigator.Changed += (_, snapshot) => changes.Add(snapshot);

        // Act
        await fixture.Section.PushAsync(new ContentPage { DataContext = sharedModel, Content = content })
            .WaitAsync(PageScopeNavigationFixture.Timeout);

        // Assert
        var pushed = events.Should().ContainSingle().Which;
        var second = changes.Should().ContainSingle().Which;
        second.Should().BeSameAs(navigator.Current).And.NotBeSameAs(first);
        second.CurrentContent.Should().BeSameAs(first.CurrentContent);
        first.CurrentPageId.Should().NotBeNull().And.Be(pushed.Previous?.InstanceId);
        second.CurrentPageId.Should().Be(pushed.Current.InstanceId).And.NotBe(first.CurrentPageId);

        changes.Clear();
        (await navigator.GoBackAsync().WaitAsync(PageScopeNavigationFixture.Timeout))
            .Should().Be(NavigationResult.Completed);
        changes.Should().ContainSingle().Which.CurrentPageId.Should().Be(first.CurrentPageId);
    }

    [AvaloniaFact]
    public async Task CurrentPageId_RetainedSnapshot_AllowsPoppedPageToBeCollected()
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        var probe = new CollectionProbe();

        // Act
        var snapshot = await CapturePoppedPageAsync(fixture, probe).WaitAsync(PageScopeNavigationFixture.Timeout);

        // Assert
        await probe.VerifyReleasedAsync();
        snapshot.CurrentContent.Should().BeNull();
        snapshot.CurrentPageId.Should().NotBeNull();
    }

    [AvaloniaFact]
    public async Task Changed_ThrowingObserver_DoesNotFailCommittedPushOrSkipOtherSubscribers()
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        var navigator = fixture.Session.Navigation;
        NavigationSnapshot? delivered = null;
        navigator.Changed += (_, snapshot) =>
        {
            if (snapshot.CurrentContent is int)
            {
                throw new FormatException();
            }
        };
        navigator.Changed += (_, snapshot) => delivered = snapshot;

        // Act
        var result = await navigator.PushAsync(new ShellPageRequest(12)).WaitAsync(PageScopeNavigationFixture.Timeout);

        // Assert
        result.Should().Be(NavigationResult.Completed);
        fixture.Section.StackDepth.Should().Be(2);
        delivered.Should().BeSameAs(navigator.Current);
        navigator.Current.CurrentContent.Should().Be(12);
    }

    private static async Task<NavigationSnapshot> CapturePoppedPageAsync(PageScopeNavigationFixture fixture,
        CollectionProbe probe)
    {
        var page = new ContentPage();
        probe.Watch(page);
        var navigator = fixture.Session.Navigation;
        await fixture.Section.PushAsync(page);
        var snapshot = navigator.Current;
        (await navigator.GoBackAsync()).Should().Be(NavigationResult.Completed);
        await fixture.Session.WhenPagesReleasedAsync();
        fixture.Window.UpdateLayout();
        return snapshot;
    }
}

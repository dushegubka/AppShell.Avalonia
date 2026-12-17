namespace AppShell.Avalonia.Tests.Navigation.Events;

using AwesomeAssertions;
using global::Avalonia.Headless.XUnit;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Tests.Navigation.Pages.Support;

public sealed class SnapshotDeliveryTests
{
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
}

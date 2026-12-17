namespace AppShell.Avalonia.Tests.Navigation.Contracts;

using AwesomeAssertions;
using global::Avalonia.Headless.XUnit;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Tests.Navigation.Regions;

public sealed class NavigatorBindingTests
{
    [AvaloniaFact]
    public async Task CompiledBindings_ChangedOwner_UseTheNewStackAndItsOwnOverlays()
    {
        // Arrange
        await using var fixture = new RegionFixture();
        var view = new NavigatorBindings { DataContext = fixture.Root };
        var nav = fixture.Reader;
        await nav.PushAsync(AppShellPages.RegionMessage, 4).WaitAsync(RegionFixture.Timeout);
        await nav.PushAsync(AppShellPages.RegionMessage, 5).WaitAsync(RegionFixture.Timeout);
        nav.CanGoBack.Should().BeTrue();
        view.Children[1].Tag.Should().BeSameAs(fixture.Root.Dialogs);

        // Act
        view.DataContext = nav;

        // Assert
        view.Children[0].Tag.Should().Be(true);
        view.Children[1].Tag.Should().BeSameAs(nav.Dialogs);
        view.Children[2].Tag.Should().BeSameAs(nav.Modals);
        view.Children[3].Tag.Should().BeSameAs(nav.Popups);
        view.Children[4].Tag.Should().BeSameAs(nav.BottomSheets);
        view.Children[5].Tag.Should().BeSameAs(nav.Toasts);
    }
}

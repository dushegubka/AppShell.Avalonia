namespace AppShell.Avalonia.Tests.Navigation.Regions;

using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using AwesomeAssertions;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Regions;
using global::AppShell.Avalonia.Navigation.Sections;

public sealed class DeferredNavigationTests
{
    [AvaloniaFact]
    public async Task ResetSection_ImmediatelyAfterOpeningRegion_ResetsTheWindowStack()
    {
        // Arrange
        await using var fixture = new RegionFixture();
        var region = new NavigationRegion();
        var root = fixture.Window.Section.CurrentPage;
        var host = new NavigationPage { PageTransition = null };
        AppShell.SetRegion(host, region);
        var owner = new ContentPage { Content = new Grid { Children = { host } } };
        await fixture.Root.PushAsync(new ShellPageRequest(owner)).WaitAsync(RegionFixture.Timeout);

        // Act
        var result = await region.ResetSectionAsync(new ShellSectionId("main")).WaitAsync(RegionFixture.Timeout);

        // Assert
        result.Should().Be(NavigationResult.Completed);
        fixture.Window.Section.StackDepth.Should().Be(1);
        fixture.Window.Section.CurrentPage.Should().BeSameAs(root);
        host.StackDepth.Should().Be(0);
    }

    [AvaloniaFact]
    public async Task SectionCommands_UnboundRegion_ReturnHostUnavailableWithoutWaitingIndefinitely()
    {
        // Arrange
        await using var region = new NavigationRegion();
        var section = new ShellSectionId("main");

        // Act
        var selected = await region.SelectSectionAsync(section).WaitAsync(RegionFixture.Timeout);
        var reset = await region.ResetSectionAsync(section).WaitAsync(RegionFixture.Timeout);

        // Assert
        selected.Should().Be(NavigationResult.HostUnavailable);
        reset.Should().Be(NavigationResult.HostUnavailable);
        region.Parent.Should().BeNull();
    }

    [AvaloniaFact]
    public async Task Dispose_PushDuringDetach_FinishesWithoutWaitingForAnotherHost()
    {
        // Arrange
        await using var f = new RegionFixture();
        var reader = f.Reader;
        await reader.PushViewModelAsync("opened").WaitAsync(RegionFixture.Timeout);
        Task<NavigationResult>? pending = null;
        reader.Changed += (_, snapshot) =>
        {
            if (snapshot.CurrentContent is null)
            {
                pending = reader.PushViewModelAsync("late");
            }
        };

        // Act
        await reader.DisposeAsync().AsTask().WaitAsync(RegionFixture.Timeout);

        // Assert
        pending.Should().NotBeNull();
        (await pending!.WaitAsync(RegionFixture.Timeout)).Should().Be(NavigationResult.HostUnavailable);
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task LeaveGuard_RequiresAttachmentFromPendingBack_DoesNotWaitForItself(bool previouslyAttached)
    {
        // Arrange
        await using var f = new RegionFixture();
        await using var unused = new NavigationRegion();
        var region = previouslyAttached ? f.Reader : unused;
        using var limit = new CancellationTokenSource(RegionFixture.Timeout);
        var token = limit.Token;
        var nested = NavigationResult.Completed;
        await f.Root.PushAsync(new ShellPageContent("editor", CanLeaveAsync: async _ =>
        {
            await Task.Yield();
            nested = await region.PushViewModelAsync("pending", cancellationToken: token);
            return true;
        }), token);

        // Act
        var result = await f.Root.GoBackAsync(token).WaitAsync(token);

        // Assert
        result.Should().Be(NavigationResult.Completed);
        nested.Should().Be(NavigationResult.HostUnavailable);
        f.Window.Section.StackDepth.Should().Be(1);
        f.Host.StackDepth.Should().Be(0);
    }
}

namespace AppShell.Avalonia.Tests.Navigation.Regions;

using AwesomeAssertions;
using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Regions;
using global::AppShell.Avalonia.Navigation.DeepLinks;
using global::Avalonia.Threading;
using global::AppShell.Avalonia.Navigation.Events;
using global::AppShell.Avalonia.Navigation.Sections;
using global::AppShell.Avalonia.Overlays.Hosting;
using Microsoft.Extensions.DependencyInjection;

public sealed class RegionIntegrationTests
{
    [AvaloniaFact]
    public async Task Events_WindowAndLocalSubscribers_ReceiveOnlyTheirOwnChanges()
    {
        // Arrange
        await using var a = new RegionFixture();
        await using var b = new RegionFixture();
        var local = new List<PagePushed>();
        var window = new List<RegionNavigationEvent>();
        var foreign = new List<RegionNavigationEvent>();
        using var win = a.Window.Session.NavigationEvents.Subscribe<RegionNavigationEvent>(window.Add);
        using var other = b.Window.Session.NavigationEvents.Subscribe<RegionNavigationEvent>(foreign.Add);

        // Act
        using (a.Reader.NavigationEvents.Subscribe<PagePushed>(local.Add))
        {
            await a.Reader.PushAsync(new ShellPageRequest("one")).WaitAsync(RegionFixture.Timeout);
        }

        await a.Reader.PushAsync(new ShellPageRequest("two")).WaitAsync(RegionFixture.Timeout);

        // Assert
        local.Should().ContainSingle();
        window.Should().HaveCount(2);
        window[0].Source.Should().Be(a.Reader.Id);
        window[0].Event.Should().BeSameAs(local.Single());
        foreign.Should().BeEmpty();
    }

    [AvaloniaFact]
    public async Task Dialog_LocalHost_OnlyBlocksItsRegionAndHandlesBackBeforeHistory()
    {
        // Arrange
        await using var f = new RegionFixture();
        f.Layout.Children.Remove(f.Host);
        var local = new AppShellOverlayHost
        {
            Session = f.Reader.Session,
            Content = f.Host,
            Theme = f.Window.Host.Theme
        };
        f.Layout.Children.Add(local);
        await Dispatcher.UIThread.InvokeAsync(f.Window.Window.UpdateLayout, DispatcherPriority.Background);
        (await f.Reader.PushAsync(new ShellPageRequest("one")).WaitAsync(RegionFixture.Timeout))
            .Should().Be(NavigationResult.Completed);
        (await f.Reader.PushAsync(new ShellPageRequest("two"))).Should().Be(NavigationResult.Completed);
        var confirmation = f.Reader.Session.Dialogs.ConfirmAsync("Apply?");
        await Dispatcher.UIThread.InvokeAsync(f.Window.Window.UpdateLayout, DispatcherPriority.Background);
        local.HasModal.Should().BeTrue();
        f.Window.Host.HasModal.Should().BeFalse();

        // Act
        var result = await f.Root.GoBackAsync().WaitAsync(RegionFixture.Timeout);

        // Assert
        result.Should().Be(NavigationResult.Completed);
        (await confirmation.WaitAsync(RegionFixture.Timeout)).Should().BeFalse();
        local.HasModal.Should().BeFalse();
        f.Host.StackDepth.Should().Be(2);
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task DeepLink_ColdParent_OpensSectionAndTypedChildWithoutContainer(bool visible)
    {
        // Arrange
        await using var f = new RegionFixture();
        var reader = new NavigationRegion();
        var host = new NavigationPage { PageTransition = null, IsVisible = visible };
        AppShell.SetRegion(host, reader);
        var parent = new ShellPageRequest(new Grid { Children = { host } })
        {
            Options = new ShellPageOptions { Section = new ShellSectionId("other") }
        };
        f.Window.OtherSection.PageTransition = null;
        var links = new ShellDeepLinks().MapRegion("mail://messages/{id:int}", reader,
            AppShellPages.RegionMessage, f.Root, parent);

        // Act
        var result = await links.OpenAsync(new Uri("mail://messages/32")).WaitAsync(RegionFixture.Timeout);

        // Assert
        result.Should().Be(NavigationResult.Completed);
        f.Window.Shell.SelectedSection.Should().BeSameAs(f.Window.OtherSection);
        host.CurrentPage!.DataContext.Should().BeOfType<RegionMessageViewModel>().Which.Number.Should().Be(32);
        f.Host.StackDepth.Should().Be(0);
        f.Window.OtherSection.StackDepth.Should().Be(2);
    }
}

namespace AppShell.Avalonia.Tests.Navigation.Panes;

using AwesomeAssertions;
using global::Avalonia.Controls;
using global::Avalonia.Threading;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Panes;
using global::AppShell.Avalonia.Tests.Navigation.Regions;
using global::Avalonia.Headless.XUnit;

public sealed class RegionPaneTests
{
    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Push_OnlyForegroundNavigationRevealsTarget(bool activate)
    {
        // Arrange
        await using var fixture = new RegionFixture();
        var primary = AttachPanes(fixture);
        var request = new ShellPageRequest("detail") { Options = new PageOptions { ActivateRegion = activate } };

        // Act
        var opened = await fixture.Reader.PushAsync(request).WaitAsync(RegionFixture.Timeout);

        // Assert
        opened.Should().Be(NavigationResult.Completed);
        fixture.Host.IsVisible.Should().Be(activate);
        primary.IsVisible.Should().Be(!activate);
        fixture.Reader.Current.CurrentContent.Should().Be("detail");
    }

    [AvaloniaFact]
    public async Task RejectReplacement_DoesNotSelectHiddenPane()
    {
        // Arrange
        await using var fixture = new RegionFixture();
        var primary = AttachPanes(fixture);
        var draft = new ShellPageContent("draft", CanLeaveAsync: _ => ValueTask.FromResult(false));
        await fixture.Reader.PushAsync(new ShellPageRequest(draft)
        {
            Options = new PageOptions { ActivateRegion = false }
        }).WaitAsync(RegionFixture.Timeout);

        // Act
        var result = await fixture.Reader.ReplaceStackAsync(new ShellPageRequest("new"))
            .WaitAsync(RegionFixture.Timeout);

        // Assert
        result.Should().Be(NavigationResult.Rejected);
        primary.IsVisible.Should().BeTrue();
        fixture.Host.IsVisible.Should().BeFalse();
        fixture.Reader.Current.CurrentContent.Should().Be("draft");
    }

    [AvaloniaFact]
    public async Task Back_PopsNestedStackBeforeReturningToPrimary()
    {
        // Arrange
        await using var fixture = new RegionFixture();
        var primary = AttachPanes(fixture);
        await fixture.Reader.ReplaceStackAsync(new ShellPageRequest("record")).WaitAsync(RegionFixture.Timeout);
        await fixture.Reader.PushAsync(new ShellPageRequest("attachment")).WaitAsync(RegionFixture.Timeout);

        // Act
        var first = await fixture.Root.GoBackAsync().WaitAsync(RegionFixture.Timeout);

        // Assert
        first.Should().Be(NavigationResult.Completed);
        fixture.Host.IsVisible.Should().BeTrue();
        fixture.Reader.Current.CurrentContent.Should().Be("record");
        var second = await fixture.Root.GoBackAsync().WaitAsync(RegionFixture.Timeout);
        second.Should().Be(NavigationResult.Completed);
        primary.IsVisible.Should().BeTrue();
        fixture.Host.IsVisible.Should().BeFalse();
        fixture.Reader.Current.CurrentContent.Should().Be("record");
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Collapse_SharedReader_RemembersForegroundDestinationOnly(bool activate)
    {
        // Arrange
        await using var fixture = new RegionFixture();
        fixture.Window.Window.Width = 1080;
        var primary = AttachPanes(fixture);
        fixture.Host.IsVisible.Should().BeTrue();
        primary.IsVisible.Should().BeTrue();

        // Act
        await fixture.Reader.PushAsync(new ShellPageRequest("letter")
        {
            Options = new PageOptions { ActivateRegion = activate }
        }).WaitAsync(RegionFixture.Timeout);
        fixture.Window.Window.Width = 430;
        Dispatcher.UIThread.RunJobs();

        // Assert
        fixture.Host.IsVisible.Should().Be(activate);
        primary.IsVisible.Should().Be(!activate);
    }

    [AvaloniaFact]
    public async Task SwitchBetweenReaders_BackUsesTheVisibleStack()
    {
        // Arrange
        await using var fixture = new RegionFixture();
        var primary = AttachPanes(fixture);
        var other = new global::AppShell.Avalonia.Navigation.Regions.NavigationRegion();
        var second = new NavigationPage { PageTransition = null };
        Pane.SetMinSharedWidth(second, 900);
        fixture.Mount(other, second);
        await fixture.Reader.PushAsync(new ShellPageRequest("mail")).WaitAsync(RegionFixture.Timeout);
        await fixture.Reader.PushAsync(new ShellPageRequest("attachment")).WaitAsync(RegionFixture.Timeout);
        await other.PushAsync(new ShellPageRequest("calendar")).WaitAsync(RegionFixture.Timeout);
        second.IsVisible.Should().BeTrue();

        // Act
        Pane.GetState(fixture.Host)!.SelectCommand.Execute(null);
        var result = await fixture.Root.GoBackAsync().WaitAsync(RegionFixture.Timeout);

        // Assert
        result.Should().Be(NavigationResult.Completed);
        fixture.Reader.Current.CurrentContent.Should().Be("mail");
        other.Current.CurrentContent.Should().Be("calendar");
        primary.IsVisible.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task ReopenPanel_WithTwoReaders_PreservesLastActiveStack()
    {
        // Arrange
        await using var fixture = new RegionFixture();
        var outer = new Panel();
        var primary = new Border();
        Pane.SetIsPrimary(primary, true);
        Pane.SetMinSharedWidth(fixture.Layout, 900);
        var page = (ContentPage)fixture.Window.Section.CurrentPage!;
        page.Content = null;
        outer.Children.Add(primary);
        outer.Children.Add(fixture.Layout);
        page.Content = outer;
        var other = new global::AppShell.Avalonia.Navigation.Regions.NavigationRegion();
        fixture.Mount(other, new NavigationPage { PageTransition = null });
        Dispatcher.UIThread.RunJobs();
        await other.PushAsync(new ShellPageRequest("calendar")).WaitAsync(RegionFixture.Timeout);
        await other.PushAsync(new ShellPageRequest("event")).WaitAsync(RegionFixture.Timeout);
        await fixture.Reader.PushAsync(new ShellPageRequest("mail")).WaitAsync(RegionFixture.Timeout);
        await fixture.Reader.PushAsync(new ShellPageRequest("attachment")).WaitAsync(RegionFixture.Timeout);

        // Act
        Pane.GetState(primary)!.Select();
        Pane.GetState(fixture.Layout)!.Select();
        var result = await fixture.Root.GoBackAsync().WaitAsync(RegionFixture.Timeout);

        // Assert
        result.Should().Be(NavigationResult.Completed);
        fixture.Reader.Current.CurrentContent.Should().Be("mail");
        other.Current.CurrentContent.Should().Be("event");
    }

    private static Border AttachPanes(RegionFixture fixture)
    {
        var main = new Border();
        Pane.SetIsPrimary(main, true);
        fixture.Layout.Children.Add(main);
        Pane.SetMinSharedWidth(fixture.Host, 900);
        AppShell.SetBackHandler(fixture.Window.Section.CurrentPage!, Pane.GetGroup(fixture.Layout)!.BackCommand);
        Dispatcher.UIThread.RunJobs();
        return main;
    }
}

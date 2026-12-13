namespace AppShell.Avalonia.Tests.Navigation.Events;

using AwesomeAssertions;
using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Events;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Sections;
using global::AppShell.Avalonia.Tests.Navigation.Pages.Support;

public sealed class NavigationOutcomeTests
{
    [AvaloniaFact]
    public async Task Reset_WhenGuardRejectsAfterModalPop_PreservesCommittedEvents()
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        var decisions = new Queue<bool>([true, false]);
        await fixture.Session.Navigation.PushAsync(new ShellPageRequest(_ => ValueTask.FromResult(
            new ShellPageContent("guarded", CanLeaveAsync: _ => ValueTask.FromResult(decisions.Dequeue())))));
        await fixture.Section.PushModalAsync(new ContentPage());
        var events = new List<ShellNavigationEvent>();
        using var sub = fixture.Session.NavigationEvents.Subscribe<ShellNavigationEvent>(events.Add);

        // Act
        var result = await fixture.Session.Navigation.ResetSectionAsync(new ShellSectionId("main"));

        // Assert
        result.Should().Be(NavigationResult.Rejected);
        events.Select(item => item.GetType()).Should().Equal(typeof(ModalPagePopped), typeof(NavigationRejected));
    }

    [AvaloniaFact]
    public async Task Reselect_ResetReportsEachActualPopExactlyOnce()
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        fixture.Section.ResetOnReselect = true;
        await fixture.Section.PushAsync(new ContentPage());
        await fixture.Section.PushAsync(new ContentPage());
        var events = new List<ShellNavigationEvent>();
        using var sub = fixture.Session.NavigationEvents.Subscribe<ShellNavigationEvent>(events.Add);

        // Act
        fixture.Shell.SelectItemCommand.Execute(fixture.Section);
        await fixture.Session.Navigation.SelectSectionAsync(new ShellSectionId("main"));

        // Assert
        events.Select(item => item.GetType()).Should().Equal(typeof(PagePopped), typeof(PagePopped),
            typeof(SectionReset), typeof(SectionReselected));
    }

    [AvaloniaFact]
    public async Task ReuseCurrent_DoesNotPublishAnotherPush()
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        var events = new List<ShellNavigationEvent>();
        using var sub = fixture.Session.NavigationEvents.Subscribe<ShellNavigationEvent>(events.Add);
        var request = new ShellPageRequest("detail")
        {
            Options = new ShellPageOptions { Key = new ShellPageKey(1), Reuse = ShellPageReuse.ReuseCurrent }
        };

        // Act
        await fixture.Session.Navigation.PushAsync(request);
        await fixture.Session.Navigation.PushAsync(request);

        // Assert
        events.Should().ContainSingle().Which.Should().BeOfType<PagePushed>();
    }

    [AvaloniaFact]
    public async Task FailedFactory_PreservesOriginalExceptionAndDoesNotReportPush()
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        var events = new List<ShellNavigationEvent>();
        using var sub = fixture.Session.NavigationEvents.Subscribe<ShellNavigationEvent>(events.Add);
        var error = new FormatException();

        // Act
        var navigation = fixture.Session.Navigation;
        Func<Task> push = () => navigation.PushAsync(new ShellPageRequest(_ => throw error));

        // Assert
        (await push.Should().ThrowAsync<FormatException>()).Which.Should().BeSameAs(error);
        events.Should().ContainSingle().Which.Should().BeOfType<NavigationFailed>().Which.Error.Should()
            .BeSameAs(error);
    }

    [AvaloniaFact]
    public async Task LateSubscriber_RemovingMiddlePage_KeepsKeyEvenAfterScopeRelease()
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        var page = new ContentPage();
        var key = new ShellPageKey(4);
        await fixture.Session.Navigation.PushAsync(new ShellPageRequest(page)
        {
            Options = new ShellPageOptions { Key = key }
        });
        await fixture.Section.PushAsync(new ContentPage());
        var removed = new List<PageRemoved>();
        using var sub = fixture.Session.NavigationEvents.Subscribe<PageRemoved>(removed.Add);

        // Act
        fixture.Section.RemovePage(page);

        // Assert
        removed.Should().ContainSingle().Which.Removed.Key.Should().Be(key);
    }
}

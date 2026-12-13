namespace AppShell.Avalonia.Tests.Navigation.Events;

using AwesomeAssertions;
using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Events;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Sections;
using global::AppShell.Avalonia.Tests.Navigation.Pages.Support;

public sealed class NavigationEventsTests
{
    [AvaloniaFact]
    public async Task PushAndBack_OnlyNotifyTheInitiatingWindow()
    {
        // Arrange
        await using var a = new PageScopeNavigationFixture();
        await using var b = new PageScopeNavigationFixture();
        var events = new List<ShellNavigationEvent>();
        var other = new List<PagePushed>();
        using var all = a.Session.NavigationEvents.Subscribe<ShellNavigationEvent>(events.Add);
        using var unrelated = b.Session.NavigationEvents.Subscribe<PagePushed>(other.Add);
        var key = new ShellPageKey(42);

        // Act
        await a.Session.Navigation.PushAsync(new ShellPageRequest("detail")
        {
            Options = new ShellPageOptions { Key = key }
        });
        await a.Session.Navigation.GoBackAsync();

        // Assert
        other.Should().BeEmpty();
        events.Should().HaveCount(2);
        var pushed = events[0].Should().BeOfType<PagePushed>().Which;
        var popped = events[1].Should().BeOfType<PagePopped>().Which;
        pushed.Current.Key.Should().Be(key);
        popped.Removed.Should().Be(pushed.Current);
        popped.Current.Should().Be(pushed.Previous);
    }

    [AvaloniaFact]
    public async Task RejectedBack_ReportsOnlyTheRejection()
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        await fixture.Session.Navigation.PushAsync(new ShellPageRequest(_ => ValueTask.FromResult(
            new ShellPageContent("edit", CanLeaveAsync: static _ => ValueTask.FromResult(false)))));
        var events = new List<ShellNavigationEvent>();
        using var sub = fixture.Session.NavigationEvents.Subscribe<ShellNavigationEvent>(events.Add);

        // Act
        var result = await fixture.Session.Navigation.GoBackAsync();

        // Assert
        result.Should().Be(NavigationResult.Rejected);
        events.Should().ContainSingle().Which.Should().BeOfType<NavigationRejected>()
            .Which.Result.Should().Be(NavigationResult.Rejected);
    }

    [AvaloniaFact]
    public async Task NativeStack_ReportsActualReplacementAndModalChanges()
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        var events = new List<ShellNavigationEvent>();
        using var sub = fixture.Session.NavigationEvents.Subscribe<ShellNavigationEvent>(events.Add);

        // Act
        await fixture.Section.PushAsync(new ContentPage());
        await fixture.Section.ReplaceAsync(new ContentPage());
        await fixture.Section.PushModalAsync(new ContentPage());
        await fixture.Section.PopModalAsync();
        await fixture.Section.PopAsync();

        // Assert
        events.Select(item => item.GetType()).Should().Equal(typeof(PagePushed), typeof(PageReplaced),
            typeof(ModalPagePushed), typeof(ModalPagePopped), typeof(PagePopped));
    }

    [AvaloniaFact]
    public async Task ThrowingHandler_DoesNotBreakNavigationOrOtherSubscribers()
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        var received = new List<SectionChanged>();
        using var first = fixture.Session.NavigationEvents.Subscribe<SectionChanged>(_ => throw new FormatException());
        var second = fixture.Session.NavigationEvents.Subscribe<SectionChanged>(received.Add);

        // Act
        var result = await fixture.Session.Navigation.SelectSectionAsync(new ShellSectionId("other"));
        second.Dispose();
        fixture.Shell.SelectedIndex = 0;

        // Assert
        result.Should().Be(NavigationResult.Completed);
        received.Should().ContainSingle().Which.Current.Should().Be(new ShellSectionId("other"));
    }
}

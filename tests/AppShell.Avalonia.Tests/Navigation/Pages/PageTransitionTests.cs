namespace AppShell.Avalonia.Tests.Navigation.Pages;

using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using AwesomeAssertions;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Sections;
using global::AppShell.Avalonia.Tests.Navigation.Pages.Support;

public sealed class PageTransitionTests
{
    [AvaloniaFact]
    public async Task Push_SelectsTheSpecifiedSectionAndOpensInItsStack()
    {
        await using var fixture = new PageScopeNavigationFixture();
        fixture.OtherSection.PageTransition = null;
        var page = new ContentPage();

        var opened = await fixture.Session.Navigation.PushAsync(new ShellPageRequest(page)
        {
            Options = new ShellPageOptions { Section = new ShellSectionId("other") }
        });

        opened.Should().Be(NavigationResult.Completed);
        fixture.Shell.SelectedSection.Should().BeSameAs(fixture.OtherSection);
        fixture.OtherSection.CurrentPage.Should().BeSameAs(page);
        fixture.Section.NavigationStack.Should().ContainSingle();

        (await fixture.Session.Navigation.GoBackAsync()).Should().Be(NavigationResult.Completed);
        (await fixture.Session.Navigation.GoBackAsync()).Should().Be(NavigationResult.NoHistory);
        fixture.Session.Navigation.CanGoBack.Should().BeFalse();
        fixture.Shell.SelectedSection.Should().BeSameAs(fixture.OtherSection);
    }

    [AvaloniaFact]
    public async Task PushAndBack_UseThePageSpecificNativeTransitions()
    {
        await using var fixture = new PageScopeNavigationFixture();
        var enter = new RecordingTransition();
        var exit = new RecordingTransition();

        var opened = await fixture.Session.Navigation.PushAsync(new ShellPageRequest(new ContentPage())
        {
            Options = new ShellPageOptions { Transitions = new ShellPageTransitions(enter, exit) }
        });

        opened.Should().Be(NavigationResult.Completed);
        enter.Calls.Should().Be(1);
        exit.Calls.Should().Be(0);
        (await fixture.Session.Navigation.GoBackAsync()).Should().Be(NavigationResult.Completed);
        exit.Calls.Should().Be(1);
    }
}

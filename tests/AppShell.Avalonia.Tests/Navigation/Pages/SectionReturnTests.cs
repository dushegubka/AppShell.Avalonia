namespace AppShell.Avalonia.Tests.Navigation.Pages;

using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Interactivity;
using AwesomeAssertions;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Sections;
using global::AppShell.Avalonia.Tests.Navigation.Pages.Support;

public sealed class SectionReturnTests
{
    [AvaloniaFact]
    public async Task Back_WhenReturnIsEnabled_PopsDetailsThenReturnsToTheOriginalStack()
    {
        await using var fixture = new PageScopeNavigationFixture();
        fixture.OtherSection.PageTransition = null;
        var source = new ContentPage();
        await fixture.Session.Navigation.PushAsync(new ShellPageRequest(source));
        await fixture.Session.Navigation.PushAsync(new ShellPageRequest(new ContentPage())
        {
            Options = new ShellPageOptions
            {
                Section = new ShellSectionId("other"),
                ReturnToPreviousSectionOnBack = true
            }
        });

        (await fixture.Session.Navigation.GoBackAsync()).Should().Be(NavigationResult.Completed);
        fixture.Shell.SelectedSection.Should().BeSameAs(fixture.OtherSection);
        fixture.OtherSection.NavigationStack.Should().ContainSingle();
        fixture.Session.Navigation.CanGoBack.Should().BeTrue();

        (await fixture.Session.Navigation.GoBackAsync()).Should().Be(NavigationResult.Completed);

        fixture.Shell.SelectedSection.Should().BeSameAs(fixture.Section);
        fixture.Section.CurrentPage.Should().BeSameAs(source);
        await fixture.Session.Navigation.SelectSectionAsync(new ShellSectionId("other"));
        (await fixture.Session.Navigation.GoBackAsync()).Should().Be(NavigationResult.NoHistory);
    }

    [AvaloniaFact]
    public async Task Back_WhenRootDeniesLeaving_ConsumesSystemBackAndPreservesTheReturn()
    {
        await using var fixture = new PageScopeNavigationFixture();
        fixture.OtherSection.PageTransition = null;
        await fixture.Session.Navigation.PushAsync(new ShellPageRequest(new ContentPage())
        {
            Options = new ShellPageOptions
            {
                Section = new ShellSectionId("other"),
                ReturnToPreviousSectionOnBack = true
            }
        });
        await fixture.Session.Navigation.GoBackAsync();
        var root = fixture.OtherSection.CurrentPage!;
        var allow = false;
        var attempts = 0;
        AppShell.SetCanLeaveCommand(root, new SectionLeaveCommand(request =>
        {
            attempts++;
            if (allow)
            {
                request.Allow();
            }
            else
            {
                request.Deny();
            }
        }));

        var systemBack = new RoutedEventArgs(TopLevel.BackRequestedEvent);
        fixture.Window.RaiseEvent(systemBack);
        systemBack.Handled.Should().BeTrue();
        (await fixture.Session.Navigation.GoBackAsync()).Should().Be(NavigationResult.Rejected);

        attempts.Should().Be(2);
        fixture.OtherSection.CurrentPage.Should().BeSameAs(root);
        fixture.Shell.SelectedSection.Should().BeSameAs(fixture.OtherSection);
        fixture.Session.Navigation.CanGoBack.Should().BeTrue();

        allow = true;
        (await fixture.Session.Navigation.GoBackAsync()).Should().Be(NavigationResult.Completed);
        fixture.Shell.SelectedSection.Should().BeSameAs(fixture.Section);
    }

    [AvaloniaFact]
    public async Task Back_WhenLaterCrossSectionOpeningOptsOut_DiscardsTheOldReturn()
    {
        await using var fixture = new PageScopeNavigationFixture();
        fixture.OtherSection.PageTransition = null;
        var section = new ShellSectionId("other");
        await fixture.Session.Navigation.PushAsync(new ShellPageRequest(new ContentPage())
        {
            Options = new ShellPageOptions { Section = section, ReturnToPreviousSectionOnBack = true }
        });
        (await fixture.Session.Navigation.GoBackAsync()).Should().Be(NavigationResult.Completed);
        (await fixture.Session.Navigation.SelectSectionAsync(new ShellSectionId("main"))).Should()
            .Be(NavigationResult.Completed);

        (await fixture.Session.Navigation.PushAsync(new ShellPageRequest(new ContentPage())
        {
            Options = new ShellPageOptions { Section = section }
        })).Should().Be(NavigationResult.Completed);
        (await fixture.Session.Navigation.GoBackAsync()).Should().Be(NavigationResult.Completed);
        (await fixture.Session.Navigation.GoBackAsync()).Should().Be(NavigationResult.NoHistory);
        fixture.Shell.SelectedSection.Should().BeSameAs(fixture.OtherSection);
    }

    [AvaloniaFact]
    public async Task Back_WhenPreviousSectionIsTemporarilyDisabled_DoesNotConsumeSystemBack()
    {
        await using var fixture = new PageScopeNavigationFixture();
        fixture.OtherSection.PageTransition = null;
        await fixture.Session.Navigation.PushAsync(new ShellPageRequest(new ContentPage())
        {
            Options = new ShellPageOptions
            {
                Section = new ShellSectionId("other"),
                ReturnToPreviousSectionOnBack = true
            }
        });
        (await fixture.Session.Navigation.GoBackAsync()).Should().Be(NavigationResult.Completed);

        TabbedPage.SetIsTabEnabled(fixture.Section, false);

        fixture.Session.Navigation.CanGoBack.Should().BeFalse();
        var systemBack = new RoutedEventArgs(TopLevel.BackRequestedEvent);
        fixture.Window.RaiseEvent(systemBack);
        systemBack.Handled.Should().BeFalse();
        (await fixture.Session.Navigation.GoBackAsync()).Should().Be(NavigationResult.NoHistory);

        TabbedPage.SetIsTabEnabled(fixture.Section, true);

        fixture.Session.Navigation.CanGoBack.Should().BeTrue();
        (await fixture.Session.Navigation.GoBackAsync()).Should().Be(NavigationResult.Completed);
        fixture.Shell.SelectedSection.Should().BeSameAs(fixture.Section);
    }

    [AvaloniaFact]
    public async Task Back_WhenPreviousSectionWasRemoved_DoesNotLeaveTheCurrentRoot()
    {
        await using var fixture = new PageScopeNavigationFixture();
        fixture.OtherSection.PageTransition = null;
        await fixture.Session.Navigation.PushAsync(new ShellPageRequest(new ContentPage())
        {
            Options = new ShellPageOptions
            {
                Section = new ShellSectionId("other"),
                ReturnToPreviousSectionOnBack = true
            }
        });
        await fixture.Session.Navigation.GoBackAsync();
        fixture.Shell.Items.Remove(fixture.Section);

        fixture.Session.Navigation.CanGoBack.Should().BeFalse();
        (await fixture.Session.Navigation.GoBackAsync()).Should().Be(NavigationResult.NoHistory);
        fixture.Shell.SelectedSection.Should().BeSameAs(fixture.OtherSection);
    }
}

namespace AppShell.Avalonia.Tests.Navigation.Pages;

using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using AwesomeAssertions;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Sections;
using global::AppShell.Avalonia.Tests.Navigation.Pages.Support;

public sealed class PageReuseTests
{
    [AvaloniaFact]
    public async Task Push_ReusesKeyedPageBeforeCallingTheFactory()
    {
        await using var fixture = new PageScopeNavigationFixture();
        var key = new ShellPageKey(42);
        var page = new ContentPage();
        await fixture.Session.Navigation.PushAsync(new ShellPageRequest(page)
        {
            Options = new ShellPageOptions { Key = key }
        });

        var reopened = await fixture.Session.Navigation.PushAsync(
            new ShellPageRequest(_ => throw new InvalidOperationException())
            {
                Options = new ShellPageOptions { Key = key, Reuse = ShellPageReuse.ReuseCurrent }
            });

        reopened.Should().Be(NavigationResult.Completed);
        fixture.Section.CurrentPage.Should().BeSameAs(page);
        fixture.Section.NavigationStack.Should().HaveCount(2);
    }

    [AvaloniaFact]
    public async Task Push_PopToExistingRetainsTheKeyedPageAndReleasesPagesAboveIt()
    {
        await using var fixture = new PageScopeNavigationFixture();
        var key = new ShellPageKey(42);
        var page = new ContentPage();
        var above = new PageScopeNavigationTrackingLifetime();
        await fixture.Session.Navigation.PushAsync(new ShellPageRequest(page)
        {
            Options = new ShellPageOptions { Key = key }
        });
        await fixture.Session.Navigation.PushAsync(new ShellPageRequest(_ => ValueTask.FromResult(
            new ShellPageContent("above", Lifetime: above))));

        var reopened = await fixture.Session.Navigation.PushAsync(
            new ShellPageRequest(_ => throw new InvalidOperationException())
            {
                Options = new ShellPageOptions { Key = key, Reuse = ShellPageReuse.PopToExisting }
            });
        await fixture.Session.WhenPagesReleasedAsync();

        reopened.Should().Be(NavigationResult.Completed);
        fixture.Section.CurrentPage.Should().BeSameAs(page);
        fixture.Section.NavigationStack.Should().HaveCount(2);
        above.Released.Should().BeTrue();
    }

    [AvaloniaFact]
    public async Task Push_StillReusesALiveKeyedPageAfterItsSectionIsReadded()
    {
        await using var fixture = new PageScopeNavigationFixture();
        var key = new ShellPageKey(42);
        var page = new ContentPage();
        await fixture.Session.Navigation.PushAsync(new ShellPageRequest(page)
        {
            Options = new ShellPageOptions { Key = key }
        });

        fixture.Shell.Items.Remove(fixture.Section);
        fixture.Shell.Items.Add(fixture.Section);

        var opened = await fixture.Session.Navigation.PushAsync(
            new ShellPageRequest(_ => throw new InvalidOperationException())
            {
                Options = new ShellPageOptions
                {
                    Section = new ShellSectionId("main"), Key = key, Reuse = ShellPageReuse.ReuseCurrent
                }
            });

        opened.Should().Be(NavigationResult.Completed);
        fixture.Section.CurrentPage.Should().BeSameAs(page);
        fixture.Section.NavigationStack.Should().HaveCount(2);

        (await fixture.Session.Navigation.GoBackAsync()).Should().Be(NavigationResult.Completed);
        await fixture.Section.PushAsync(page);
        var replacement = new ContentPage();
        await fixture.Session.Navigation.PushAsync(new ShellPageRequest(replacement)
        {
            Options = new ShellPageOptions { Key = key, Reuse = ShellPageReuse.ReuseCurrent }
        });
        fixture.Section.CurrentPage.Should().BeSameAs(replacement);

        fixture.Shell.Items.Remove(fixture.Section);
        (await fixture.Section.PopAsync()).Should().BeSameAs(replacement);
        await fixture.Section.PushAsync(replacement);
        fixture.Shell.Items.Add(fixture.Section);

        var final = new ContentPage();
        await fixture.Session.Navigation.PushAsync(new ShellPageRequest(final)
        {
            Options = new ShellPageOptions
            {
                Section = new ShellSectionId("main"), Key = key, Reuse = ShellPageReuse.ReuseCurrent
            }
        });
        fixture.Section.CurrentPage.Should().BeSameAs(final);
    }

    [AvaloniaFact]
    public async Task Push_DeclinedSectionChangeDoesNotCreateThePage()
    {
        await using var fixture = new PageScopeNavigationFixture();
        await fixture.Session.Navigation.PushAsync(new ShellPageRequest(_ => ValueTask.FromResult(
            new ShellPageContent("guarded", CanLeaveAsync: static _ => ValueTask.FromResult(false)))));

        var opened = await fixture.Session.Navigation.PushAsync(
            new ShellPageRequest(_ => throw new InvalidOperationException())
            {
                Options = new ShellPageOptions { Section = new ShellSectionId("other") }
            });

        opened.Should().Be(NavigationResult.Rejected);
        fixture.Shell.SelectedSection.Should().BeSameAs(fixture.Section);
        fixture.OtherSection.NavigationStack.Should().ContainSingle();
    }
}

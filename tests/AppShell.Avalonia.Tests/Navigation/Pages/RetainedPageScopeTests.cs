namespace AppShell.Avalonia.Tests.Navigation.Pages;

using System.ComponentModel;
using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using AwesomeAssertions;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Lifecycle;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Sections;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Lifetimes;
using Support;
using global::AppShell.Avalonia.Tests.Controls.Sections.Support;

public sealed class RetainedPageScopeTests
{
    [AvaloniaFact(Timeout = 10000)]
    public async Task ReinsertDuringLifecycleRemoval_ReusesKeyedPageOnNextSelection()
    {
        // Arrange
        await using var fixture = new SectionAttachmentFixture();
        var navigation = fixture.Session.Navigation;
        var page = new ContentPage();
        var lifecycle = new ShellLifecycle();
        AppShell.SetLifecycle(page, lifecycle);
        var options = PageOptions.ReuseExisting(42);
        await navigation.PushAsync(new ShellPageRequest(page) { Options = options });
        var shell = fixture.Shell;
        var section = fixture.Section;
        shell.SelectedItem = fixture.OtherSection;

        void Reinsert(object? sender, PropertyChangedEventArgs change)
        {
            if (change.PropertyName == nameof(ShellLifecycle.IsRemoved) && lifecycle.IsRemoved)
            {
                shell.Items.Add(section);
            }
        }

        // Act
        lifecycle.PropertyChanged += Reinsert;
        try
        {
            shell.Items.Remove(section);
        }
        finally
        {
            lifecycle.PropertyChanged -= Reinsert;
        }

        var result = await navigation.PushAsync(new ShellPageRequest(new ContentPage())
        {
            Options = options with { Section = new ShellSectionId("main") }
        });

        // Assert
        shell.Items.Should().Contain(section);
        result.Should().Be(NavigationResult.Completed);
        fixture.Section.CurrentPage.Should().BeSameAs(page);
        fixture.Section.StackDepth.Should().Be(2);
    }

    [AvaloniaFact(Timeout = 10000)]
    public async Task BulkPop_ReleasesEveryRemovedScopeAndRetainsRoot()
    {
        // Arrange
        await using var fixture = new SectionAttachmentFixture();
        var nav = fixture.Session.Navigation;
        var root = await nav.GetCurrentPageScopeAsync();
        var removed = new List<ShellPageScope>();
        var lifetimes = new List<PageScopeNavigationTrackingLifetime>();
        for (var index = 0; index < 12; index++)
        {
            var lifetime = new PageScopeNavigationTrackingLifetime();
            lifetimes.Add(lifetime);
            await nav.PushAsync(new ShellPageRequest(new ShellPageContent(new ContentPage(), Lifetime: lifetime)));
            removed.Add((await nav.GetCurrentPageScopeAsync())!);
        }

        lifetimes.Should().OnlyContain(lifetime => !lifetime.Released);

        // Act
        await fixture.Section.PopToRootAsync();
        await fixture.Session.WhenPagesReleasedAsync();
        var statuses = new List<NavigationResult>();
        foreach (var scope in removed)
        {
            statuses.Add(await nav.PopToAsync(scope));
        }

        // Assert
        lifetimes.Should().OnlyContain(lifetime => lifetime.Released);
        statuses.Should().OnlyContain(value => value == NavigationResult.UnknownPage);
        (await nav.GetCurrentPageScopeAsync()).Should().BeSameAs(root);
    }

    [AvaloniaFact(Timeout = 10000)]
    public async Task Reattach_AfterRemovingSectionWhileDetached_ReleasesOldScope()
    {
        // Arrange
        await using var fixture = new SectionAttachmentFixture();
        var navigation = fixture.Session.Navigation;
        var root = await navigation.GetCurrentPageScopeAsync();
        fixture.Shell.SelectedIndex = 1;
        var removed = await navigation.GetCurrentPageScopeAsync();
        fixture.Shell.SelectedIndex = 0;

        // Act
        fixture.Window.Content = null;
        fixture.Shell.Items.Remove(fixture.OtherSection);
        fixture.Window.Content = fixture.Shell;
        fixture.Shell.Items.Add(fixture.OtherSection);
        fixture.Shell.SelectedItem = fixture.OtherSection;

        // Assert
        (await navigation.GetCurrentPageScopeAsync()).Should().NotBeSameAs(removed);
        fixture.Shell.SelectedItem = fixture.Section;
        (await navigation.GetCurrentPageScopeAsync()).Should().BeSameAs(root);
    }
}

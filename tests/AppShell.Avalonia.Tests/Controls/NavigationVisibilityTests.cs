namespace AppShell.Avalonia.Tests.Controls;

using global::Avalonia.Controls;
using global::Avalonia.Controls.Presenters;
using global::Avalonia.Controls.Templates;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Styling;
using global::Avalonia.VisualTree;
using AwesomeAssertions;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Sections;
using global::AppShell.Avalonia.Navigation.Session;

public sealed class NavigationVisibilityTests
{
    [AvaloniaFact]
    public async Task VisibilityCallback_ChangesSection_KeepsLatestPageSettings()
    {
        // Arrange
        await using var f = new NavigationVisibilityFixture();
        var shell = f.Shell;
        var root = f.Section.CurrentPage!;
        const int Next = 1;
        AppShell.SetIsNavigationVisible(root, false);
        AppShell.SetIsFooterVisible(root, false);
        shell.PropertyChanged += (_, change) =>
        {
            if (change.Property == AppShell.IsHeaderEffectivelyVisibleProperty && !shell.IsHeaderEffectivelyVisible)
            {
                shell.SelectedIndex = Next;
            }
        };

        // Act
        AppShell.SetIsHeaderVisible(root, false);

        // Assert
        shell.SelectedIndex.Should().Be(Next);
        shell.IsHeaderEffectivelyVisible.Should().BeTrue();
        shell.IsFooterEffectivelyVisible.Should().BeTrue();
        shell.IsNavigationEffectivelyVisible.Should().BeTrue();
    }

    [AvaloniaFact]
    public async Task ChangingInactivePageVisibility_AffectsOnlyItsOwnVisit()
    {
        // Arrange
        await using var f = new NavigationVisibilityFixture();
        var timeout = TimeSpan.FromSeconds(5);
        var root = f.Section.CurrentPage!;
        var detail = new ContentPage();
        var nav = f.Session.Navigation;
        await nav.PushAsync(new ShellPageRequest(detail)).WaitAsync(timeout);

        // Act
        AppShell.SetIsNavigationVisible(root, false);
        AppShell.SetIsHeaderVisible(root, false);
        AppShell.SetIsFooterVisible(root, false);

        // Assert
        f.Shell.IsNavigationEffectivelyVisible.Should().BeTrue();
        f.Shell.IsHeaderEffectivelyVisible.Should().BeTrue();
        f.Shell.IsFooterEffectivelyVisible.Should().BeTrue();
        (await nav.GoBackAsync().WaitAsync(timeout)).Should().Be(NavigationResult.Completed);
        AppShell.SetIsNavigationVisible(detail, false);
        AppShell.SetIsNavigationVisible(detail, true);
        f.Shell.IsNavigationEffectivelyVisible.Should().BeFalse();
        f.Shell.IsHeaderEffectivelyVisible.Should().BeFalse();
        f.Shell.IsFooterEffectivelyVisible.Should().BeFalse();
        AppShell.SetIsNavigationVisible(root, true);
        f.Shell.IsNavigationEffectivelyVisible.Should().BeTrue();
    }

    [AvaloniaTheory]
    [InlineData(Dock.Top)]
    [InlineData(Dock.Bottom)]
    [InlineData(Dock.Left)]
    [InlineData(Dock.Right)]
    public async Task HiddenPage_ReclaimsSpaceAndBackRestoresTheStrip(Dock placement)
    {
        // Arrange
        await using var fixture = new NavigationVisibilityFixture();
        fixture.Shell.TabStripPlacement = placement;
        fixture.Window.UpdateLayout();
        var strip = FindStrip(fixture);
        strip.IsEffectivelyVisible.Should().BeTrue();
        var original = fixture.Section.Bounds.Size;
        var page = new ContentPage { Header = "Reader", Content = new Border() };
        AppShell.SetIsNavigationVisible(page, false);

        // Act
        (await fixture.Session.Navigation.PushAsync(new ShellPageRequest(page))).Should()
            .Be(NavigationResult.Completed);
        fixture.Window.UpdateLayout();

        // Assert
        fixture.Shell.IsNavigationEffectivelyVisible.Should().BeFalse();
        strip.IsEffectivelyVisible.Should().BeFalse();
        HeaderIsVisible(fixture).Should().BeTrue();
        if (placement is Dock.Left or Dock.Right)
        {
            fixture.Section.Bounds.Width.Should().BeGreaterThan(original.Width);
        }
        else
        {
            fixture.Section.Bounds.Height.Should().BeGreaterThan(original.Height);
        }

        (await fixture.Session.Navigation.GoBackAsync()).Should().Be(NavigationResult.Completed);
        fixture.Window.UpdateLayout();
        strip.IsEffectivelyVisible.Should().BeTrue();
        fixture.Section.Bounds.Size.Should().Be(original);
        fixture.Shell.TabStripPlacement.Should().Be(placement);
    }

    [AvaloniaFact]
    public async Task XamlBinding_ControlsTheStripAndTheNativeHeaderIndependently()
    {
        // Arrange
        await using var fixture = new NavigationVisibilityFixture();
        var template = fixture.Window.FindResource("VisibilityPage").Should().BeAssignableTo<IDataTemplate>().Which;
        var page = template.Build(null).Should().BeOfType<ContentPage>().Which;
        await fixture.Session.Navigation.PushAsync(new ShellPageRequest(page));
        fixture.Window.UpdateLayout();
        var strip = FindStrip(fixture);
        var check = page.GetVisualDescendants().OfType<CheckBox>().Single();

        // Act
        check.IsChecked = false;
        fixture.Window.UpdateLayout();

        // Assert
        AppShell.GetIsNavigationVisible(page).Should().BeFalse();
        strip.IsEffectivelyVisible.Should().BeFalse();
        HeaderIsVisible(fixture).Should().BeFalse();
        check.IsChecked = true;
        fixture.Window.UpdateLayout();
        strip.IsEffectivelyVisible.Should().BeTrue();
        HeaderIsVisible(fixture).Should().BeFalse();
        NavigationPage.SetHasNavigationBar(page, true);
        fixture.Window.UpdateLayout();
        HeaderIsVisible(fixture).Should().BeTrue();
    }

    [AvaloniaFact]
    public async Task OnlyTheActivePage_ControlsVisibilityAcrossSectionsAndModals()
    {
        // Arrange
        await using var fixture = new NavigationVisibilityFixture();
        var hidden = new ContentPage();
        AppShell.SetIsNavigationVisible(hidden, false);
        await fixture.Session.Navigation.PushAsync(new ShellPageRequest(hidden));
        fixture.Shell.IsNavigationEffectivelyVisible.Should().BeFalse();

        // Act
        await fixture.Session.Navigation.SelectSectionAsync(new ShellSectionId("other"));

        // Assert
        fixture.Shell.IsNavigationEffectivelyVisible.Should().BeTrue();
        AppShell.SetIsNavigationVisible(hidden, true);
        AppShell.SetIsNavigationVisible(hidden, false);
        fixture.Shell.IsNavigationEffectivelyVisible.Should().BeTrue();
        await fixture.Session.Navigation.SelectSectionAsync(new ShellSectionId("main"));
        fixture.Shell.IsNavigationEffectivelyVisible.Should().BeFalse();
        await fixture.Section.PushModalAsync(new ContentPage());
        fixture.Shell.IsNavigationEffectivelyVisible.Should().BeTrue();
        await fixture.Section.PopModalAsync();
        fixture.Shell.IsNavigationEffectivelyVisible.Should().BeFalse();
        AppShell.SetIsNavigationVisible(hidden, true);
        fixture.Shell.IsNavigationEffectivelyVisible.Should().BeTrue();
    }

    [AvaloniaFact]
    public async Task RejectedNavigation_PreservesTheCurrentPagePreference()
    {
        // Arrange
        await using var fixture = new NavigationVisibilityFixture();
        var hidden = new ContentPage();
        AppShell.SetIsNavigationVisible(hidden, false);
        await fixture.Session.Navigation.PushAsync(new ShellPageRequest(_ => ValueTask.FromResult(
            new ShellPageContent(hidden, CanLeaveAsync: static _ => ValueTask.FromResult(false)))));

        // Act
        var result = await fixture.Session.Navigation.GoBackAsync();

        // Assert
        result.Should().Be(NavigationResult.Rejected);
        fixture.Shell.IsNavigationEffectivelyVisible.Should().BeFalse();
        fixture.Section.CurrentPage.Should().BeSameAs(hidden);
    }

    [AvaloniaFact]
    public async Task ReplacingHiddenPage_StopsObservingItAndRestoresNavigation()
    {
        // Arrange
        await using var fixture = new NavigationVisibilityFixture();
        var original = new ContentPage();
        AppShell.SetIsNavigationVisible(original, false);
        await fixture.Session.Navigation.PushAsync(new ShellPageRequest(original));
        fixture.Shell.IsNavigationEffectivelyVisible.Should().BeFalse();

        // Act
        var replacement = new ContentPage();
        var result = await fixture.Session.Navigation.ReplaceAsync(new ShellPageRequest(replacement));
        AppShell.SetIsNavigationVisible(original, true);
        AppShell.SetIsNavigationVisible(original, false);
        fixture.Window.UpdateLayout();

        // Assert
        result.Should().Be(NavigationResult.Completed);
        fixture.Shell.IsNavigationEffectivelyVisible.Should().BeTrue();
        FindStrip(fixture).IsEffectivelyVisible.Should().BeTrue();
    }

    [AvaloniaFact]
    public async Task CustomTemplate_RepeatedReplacement_KeepsPanelsAndStackIndependent()
    {
        // Arrange
        await using var f = new NavigationVisibilityFixture();
        var header = new Border { Height = 20 };
        var footer = new Border { Height = 30 };
        f.Shell.Header = header;
        f.Shell.Footer = footer;
        var page = new ContentPage();
        var root = f.Section.CurrentPage;
        var custom = f.Window.FindResource("CustomNavigation").Should().BeOfType<ControlTheme>().Which;
        var timeout = TimeSpan.FromSeconds(5);
        (await f.Session.Navigation.PushAsync(new ShellPageRequest(page)).WaitAsync(timeout))
            .Should().Be(NavigationResult.Completed);

        // Act
        for (var i = 0; i < 10; i++)
        {
            f.Shell.Theme = null;
            f.Window.UpdateLayout();
            f.Shell.GetVisualDescendants().OfType<Border>().Should().NotContain(b => b.Name == "CustomRail");
            AppShell.SetIsHeaderVisible(page, i % 2 == 0);
            AppShell.SetIsFooterVisible(page, i % 2 != 0);
            f.Shell.Theme = custom;
            f.Window.UpdateLayout();

            // Assert
            f.Section.CurrentPage.Should().BeSameAs(page);
            f.Shell.GetVisualDescendants().OfType<Border>().Should().ContainSingle(b => b.Name == "CustomRail");
            (header.IsAttachedToVisualTree() && header.IsEffectivelyVisible).Should().Be(i % 2 == 0);
            (footer.IsAttachedToVisualTree() && footer.IsEffectivelyVisible).Should().Be(i % 2 != 0);
            f.Section.StackDepth.Should().Be(2);
        }

        (await f.Session.Navigation.GoBackAsync().WaitAsync(timeout)).Should().Be(NavigationResult.Completed);
        f.Window.UpdateLayout();
        f.Section.CurrentPage.Should().BeSameAs(root);
        header.IsAttachedToVisualTree().Should().BeTrue();
        footer.IsAttachedToVisualTree().Should().BeTrue();
        header.IsEffectivelyVisible.Should().BeTrue();
        footer.IsEffectivelyVisible.Should().BeTrue();
    }

    [AvaloniaFact]
    public async Task SwitchingTemplates_PreservesTheActivePageSetting()
    {
        // Arrange
        await using var fixture = new NavigationVisibilityFixture();
        var page = new ContentPage();
        AppShell.SetIsNavigationVisible(page, false);
        await fixture.Session.Navigation.PushAsync(new ShellPageRequest(page));

        // Act
        fixture.Shell.Theme = fixture.Window.FindResource("CustomNavigation").Should().BeOfType<ControlTheme>().Which;
        fixture.Window.UpdateLayout();
        var rail = fixture.Shell.GetVisualDescendants().OfType<Border>().Single(c => c.Name == "CustomRail");

        // Assert
        rail.IsEffectivelyVisible.Should().BeFalse();
        AppShell.SetIsNavigationVisible(page, true);
        fixture.Window.UpdateLayout();
        rail.IsEffectivelyVisible.Should().BeTrue();
        fixture.Section.CurrentPage.Should().BeSameAs(page);
    }

    [AvaloniaFact]
    public async Task HidingNavigation_ClosesTheOpenOverflowMenu()
    {
        // Arrange
        await using var fixture = new NavigationVisibilityFixture();
        fixture.Window.Width = 130;
        fixture.Window.UpdateLayout();
        var button = fixture.Shell.GetVisualDescendants().OfType<Button>()
            .Single(button => button.Name == "PART_OverflowButton");
        var menu = button.Flyout.Should().BeOfType<MenuFlyout>().Which;
        menu.ShowAt(button);
        menu.IsOpen.Should().BeTrue();

        // Act
        AppShell.SetIsNavigationVisible(fixture.Section.CurrentPage!, false);
        fixture.Window.UpdateLayout();

        // Assert
        menu.IsOpen.Should().BeFalse();
        FindStrip(fixture).IsEffectivelyVisible.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task ReattachingTheShell_ObservesOnlyTheCurrentPage()
    {
        // Arrange
        await using var fixture = new NavigationVisibilityFixture();
        var page = new ContentPage();
        AppShell.SetIsNavigationVisible(page, false);
        await fixture.Session.Navigation.PushAsync(new ShellPageRequest(page));

        // Act
        fixture.Window.Content = null;
        AppShell.SetIsNavigationVisible(page, true);
        AppShell.SetIsNavigationVisible(page, false);
        fixture.Shell.IsNavigationEffectivelyVisible.Should().BeTrue();
        fixture.Window.Content = fixture.Shell;
        fixture.Window.UpdateLayout();

        // Assert
        fixture.Shell.IsNavigationEffectivelyVisible.Should().BeFalse();
        AppShell.SetIsNavigationVisible(page, true);
        fixture.Shell.IsNavigationEffectivelyVisible.Should().BeTrue();
    }

    [AvaloniaFact]
    public async Task ReplacingSession_DoesNotFlashNavigationOnAHiddenPage()
    {
        // Arrange
        await using var fixture = new NavigationVisibilityFixture();
        await using var replacement = new AppShellSession();
        var page = new ContentPage();
        AppShell.SetIsNavigationVisible(page, false);
        await fixture.Session.Navigation.PushAsync(new ShellPageRequest(page));
        var changes = 0;
        fixture.Shell.PropertyChanged += (_, change) =>
        {
            if (change.Property == AppShell.IsNavigationEffectivelyVisibleProperty)
            {
                changes++;
            }
        };

        // Act
        fixture.Shell.Session = replacement;

        // Assert
        changes.Should().Be(0);
        fixture.Shell.IsNavigationEffectivelyVisible.Should().BeFalse();
    }

    private static bool HeaderIsVisible(NavigationVisibilityFixture fixture) =>
        fixture.Section.GetVisualDescendants().OfType<TextBlock>()
            .Any(text => text.Text == "Reader" && text.IsEffectivelyVisible);

    private static ItemsPresenter FindStrip(NavigationVisibilityFixture fixture) =>
        fixture.Shell.GetVisualDescendants().OfType<ItemsPresenter>()
            .Single(presenter => ReferenceEquals(presenter.TemplatedParent, fixture.Shell));
}

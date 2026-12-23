namespace AppShell.Avalonia.Tests.Controls.Layouts;

using AwesomeAssertions;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Interactivity;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Controls.Sections;

public sealed class NavigationCompositionTests
{
    [AvaloniaTheory]
    [InlineData(NavigationMenu.Grid)]
    [InlineData(NavigationMenu.Stepper)]
    [InlineData(NavigationMenu.Launcher)]
    [InlineData(NavigationMenu.MegaMenu)]
    public async Task Flat_PreservesSourceOrderAcrossInterleavedGroups(NavigationMenu kind)
    {
        // Arrange
        await using var f = new LayoutFixture();
        f.Shell.Resources["AppShell.TopDrawerSlideDuration"] = TimeSpan.Zero;
        var group = new SectionGroup { Header = "Projects" };
        f.Main.Group = group;
        var last = new ShellSection { Id = "docs", Header = "Reports", Group = group };
        f.Shell.Items.Add(last);
        f.Shell.NavigationLayouts.Add(new NavigationLayout
        {
            Menu = kind, GroupDisplay = GroupDisplay.Flat, Placement = Dock.Top
        });

        // Act
        f.Resize(940);
        if (kind == NavigationMenu.Launcher)
        {
            OpenMenu(f);
        }

        // Assert
        var rows = f.Shell.GetVisualDescendants().OfType<Button>().Select(row => row.DataContext)
            .OfType<NavigationNode>().Select(node => node.Section);
        rows.SequenceEqual([f.Main, f.Other, last]).Should().BeTrue();
    }

    [AvaloniaFact]
    public async Task Resize_ToDock_StaysBehindTheOpenDrawer()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var drawer = new DrawerPage { Drawer = new TextBlock { Text = "Notes" } };
        f.Shell.Drawers.Add(drawer);
        f.Shell.NavigationLayouts.Add(new NavigationLayout { Menu = NavigationMenu.Bar });
        f.Shell.NavigationLayouts.Add(new NavigationLayout { Menu = NavigationMenu.Dock, MinWidth = 680 });
        f.Resize(510);
        drawer.IsOpen = true;
        f.Resize(510);

        // Act
        f.Resize(740);

        // Assert
        drawer.IsOpen.Should().BeTrue();
        var overlay = (Panel)drawer.GetVisualParent()!;
        var index = overlay.Children.IndexOf(Surface(f));
        index.Should().BeGreaterThan(0);
        index.Should().BeLessThan(overlay.Children.IndexOf(drawer));
    }

    [AvaloniaFact]
    public async Task Dock_WithoutDefaultStyles_PageVisibilityOverridesSurfaceAndRestoresIt()
    {
        // Arrange
        await using var f = new LayoutFixture();
        f.Shell.NavigationLayouts.Add(new NavigationLayout { Menu = NavigationMenu.Dock });
        f.Resize(700);
        var surface = Surface(f);
        surface.Styles.Clear();
        var page = f.Main.CurrentPage!;

        // Act
        AppShell.SetIsNavigationVisible(page, false);
        f.Resize(700);
        var hidden = !surface.IsEffectivelyVisible;
        AppShell.SetIsNavigationVisible(page, true);
        f.Resize(700);

        // Assert
        hidden.Should().BeTrue();
        surface.IsEffectivelyVisible.Should().BeTrue();
    }

    [AvaloniaFact]
    public async Task Launcher_ManySections_KeepsSearchInViewWhenLastSectionSelected()
    {
        // Arrange
        await using var f = new LayoutFixture();
        f.Shell.Resources["AppShell.TopDrawerSlideDuration"] = TimeSpan.Zero;
        for (var index = 0; index < 36; index++)
        {
            f.Shell.Items.Add(new ShellSection
                { Id = $"s-{index}", Header = $"Section {index}", Content = new ContentPage() });
        }

        f.Shell.NavigationLayouts.Add(new NavigationLayout { Menu = NavigationMenu.Launcher, Placement = Dock.Top });
        f.Resize(940);
        f.Shell.SelectItemCommand.Execute(f.Shell.Items[^1]);
        f.Resize(940);

        // Act
        OpenMenu(f);
        var search = Surface(f).GetVisualDescendants().OfType<TextBox>().Single();

        // Assert
        search.TranslatePoint(default, f.Shell)!.Value.Y.Should().BeGreaterThanOrEqualTo(0);
        search.IsKeyboardFocusWithin.Should().BeTrue();
    }

    private static void OpenMenu(LayoutFixture f)
    {
        var open = f.Shell.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "PART_NavigationToggle");
        open.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        f.Resize(940);
    }

    private static Border Surface(LayoutFixture f) => f.Shell.GetVisualDescendants().OfType<Border>()
        .Single(x => x.Name == "PART_NavigationSurface");
}

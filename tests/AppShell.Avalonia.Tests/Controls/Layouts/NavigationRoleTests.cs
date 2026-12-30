namespace AppShell.Avalonia.Tests.Controls.Layouts;

using AwesomeAssertions;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Presenters;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Interactivity;
using global::Avalonia.Styling;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Controls.Sections;

public sealed class NavigationRoleTests
{
    [AvaloniaTheory]
    [InlineData(NavigationMenu.Sidebar, "AppShell.NavigationGroup")]
    [InlineData(NavigationMenu.MegaMenu, "AppShell.NavigationCategory")]
    public async Task Group_UsesSpecificThemeAndKeepsRowStates(NavigationMenu menu, string key)
    {
        await using var f = new LayoutFixture();
        f.Main.Group = new SectionGroup { Header = "Tools", Badge = "New" };
        var theme = new ControlTheme(typeof(Button));
        f.Shell.Resources[key] = theme;
        f.Shell.NavigationLayouts.Add(new NavigationLayout { Menu = menu });
        f.Resize(940);

        var row = f.Shell.GetVisualDescendants().OfType<Button>()
            .Single(button => button.DataContext == f.Shell.NavigationTree.First());
        row.Classes.Should().Contain("active").And.Contain("branch");
        row.Theme.Should().BeSameAs(theme);
    }

    [AvaloniaFact]
    public async Task ActiveGroup_ExposesBadgeAndSelectionIndicator()
    {
        await using var f = new LayoutFixture();
        f.Main.Group = new SectionGroup { Header = "Tools", Badge = "New" };
        f.Shell.NavigationMenu = NavigationMenu.Sidebar;
        var badge = new ControlTheme(typeof(ContentPresenter));
        var indicator = new ControlTheme(typeof(Border));
        f.Shell.Resources["AppShell.NavigationBadge"] = badge;
        f.Shell.Resources["AppShell.NavigationIndicator"] = indicator;
        f.Resize(970);

        var row = f.Shell.GetVisualDescendants().OfType<Button>()
            .Single(button => button.DataContext == f.Shell.NavigationTree.First());
        row.GetVisualDescendants().OfType<ContentPresenter>().Single(p => p.Content is "New")
            .Theme.Should().BeSameAs(badge);
        var marker = row.GetVisualDescendants().OfType<Border>().Single(b => b.Theme == indicator);
        marker.IsVisible.Should().BeTrue();
        f.Shell.SelectedIndex = 1;
        f.Resize(970);
        marker.IsVisible.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task Launcher_UsesSearchTheme()
    {
        await using var f = new LayoutFixture();
        var search = new ControlTheme(typeof(TextBox));
        f.Shell.Resources["AppShell.NavigationSearch"] = search;
        f.Shell.NavigationLayouts.Add(new NavigationLayout { Menu = NavigationMenu.Launcher, Placement = Dock.Top });
        f.Resize(800);
        var open = f.Shell.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "PART_NavigationToggle");
        open.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        f.Resize(800);
        f.Shell.GetVisualDescendants().OfType<TextBox>().Single().Theme.Should().BeSameAs(search);
    }

    [AvaloniaFact]
    public async Task Overflow_UsesFallbackThemeUnlessLayoutSpecifiesOne()
    {
        await using var f = new LayoutFixture();
        var fallback = new ControlTheme(typeof(Button));
        var local = new ControlTheme(typeof(Button));
        f.Shell.Resources["AppShell.NavigationOverflow"] = fallback;
        f.Shell.NavigationLayouts.Add(new NavigationLayout { Menu = NavigationMenu.Bar, OverflowButtonTheme = local });
        f.Shell.NavigationLayouts.Add(new NavigationLayout { Menu = NavigationMenu.Bar, MinWidth = 340 });
        f.Resize(385);
        Button More() => f.Shell.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "PART_OverflowButton");
        More().Theme.Should().BeSameAs(fallback);
        f.Resize(300);
        More().Theme.Should().BeSameAs(local);
    }
}

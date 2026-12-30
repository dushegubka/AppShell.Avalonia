namespace AppShell.Avalonia.Tests.Themes;

using AwesomeAssertions;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Media;
using global::Avalonia.Styling;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Tests.Controls.Layouts;
using global::AppShell.Avalonia.Themes;

public sealed class SemanticResourceTests
{
    [AvaloniaFact]
    public async Task ExpandableRail_UsesTheSameLengthsForItsSurfaceAndReservedSpace()
    {
        await using var fixture = new LayoutFixture();
        fixture.Shell.NavigationLayouts.Add(new NavigationLayout
        {
            Placement = Dock.Left, Menu = NavigationMenu.Rail, ShowExpandButton = true
        });
        fixture.Resize(960);
        fixture.DisableRailTransitions();
        fixture.Shell.Resources["AppShell.Size.RailWidth"] = 78d;
        fixture.Shell.Resources["AppShell.Size.SidebarWidth"] = 216d;
        fixture.Resize(960);
        fixture.Main.Bounds.Width.Should().BeApproximately(882, 1);
        fixture.Shell.IsRailExpanded = true;
        fixture.Resize(960);
        fixture.Main.Bounds.Width.Should().BeApproximately(744, 1);
    }

    [AvaloniaFact]
    public async Task FloatingDrawer_UsesLocalMarginAndRadius_AndRestoresLegacyRadius()
    {
        await using var fixture = new LayoutFixture();
        var drawer = new DrawerPage
        {
            DrawerLength = 180, DrawerPlacement = DrawerPlacement.Left,
            DrawerBehavior = DrawerBehavior.Flyout, DrawerBreakpointLength = 0,
            IsOpen = true, Drawer = new Border()
        };
        Drawer.GetLayouts(drawer).Add(new DrawerLayout { IsFloating = true });
        drawer.Resources["AppShell.DrawerFloatingRadius"] = new CornerRadius(14);
        fixture.Shell.Drawers.Add(drawer);
        fixture.Resize(840);
        var surface = drawer.GetVisualDescendants().OfType<Border>().Single(b => b.Name == "PART_DrawerSurface");
        drawer.Resources["AppShell.Radius.DrawerFloating"] = new CornerRadius(23);
        drawer.Resources["AppShell.Size.DrawerFloatingMargin"] = new Thickness(19);
        surface.CornerRadius.Should().Be(new CornerRadius(23));
        surface.Margin.Should().Be(new Thickness(19));
        drawer.Resources.Remove("AppShell.Radius.DrawerFloating");
        surface.CornerRadius.Should().Be(new CornerRadius(14));
    }

    [AvaloniaFact]
    public void SemanticOverrides_AreLiveAndScoped_AndRemovalRestoresLegacyValues()
    {
        var page = new NavigationPage();
        var other = new NavigationPage();
        var panel = new StackPanel { Children = { page } };
        var theme = new ShellTheme();
        Application.Current!.Styles.Add(theme);
        var first = new Window { Content = panel };
        var second = new Window { Content = other };
        try
        {
            first.Resources["Shell.TouchTargetSize"] = 51d;
            first.Show();
            second.Show();
            page.BarHeight.Should().Be(51);

            first.Resources["AppShell.Size.TouchTargetSize"] = 57d;
            page.BarHeight.Should().Be(57);
            other.BarHeight.Should().Be(48);

            panel.Resources["AppShell.Size.TouchTargetSize"] = 63d;
            page.BarHeight.Should().Be(63);
            panel.Resources.Remove("AppShell.Size.TouchTargetSize");
            page.BarHeight.Should().Be(57);
            first.Resources.Remove("AppShell.Size.TouchTargetSize");
            page.BarHeight.Should().Be(51);
            first.Resources.Remove("Shell.TouchTargetSize");
            page.BarHeight.Should().Be(48);
        }
        finally
        {
            first.Close();
            second.Close();
            Application.Current!.Styles.Remove(theme);
        }
    }

    [AvaloniaFact]
    public void RemovingBrush_UsesTheCurrentWindowTheme()
    {
        var window = new Window { RequestedThemeVariant = ThemeVariant.Light, Styles = { new ShellTheme() } };
        try
        {
            window.Show();
            ((ISolidColorBrush)window.Background!).Color.Should().Be(Colors.White);
            window.Resources["AppShell.Brush.Surface"] = Brushes.Coral;
            window.Background.Should().BeSameAs(Brushes.Coral);
            window.RequestedThemeVariant = ThemeVariant.Dark;
            window.Background.Should().BeSameAs(Brushes.Coral);
            window.Resources.Remove("AppShell.Brush.Surface");
            ((ISolidColorBrush)window.Background!).Color.Should().Be(Color.Parse("#1B2236"));
        }
        finally
        {
            window.Close();
        }
    }
}

namespace AppShell.Avalonia.Tests.Controls.Workspace;

using AwesomeAssertions;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Tests.Controls.Layouts;
using global::Avalonia.Headless;
using global::Avalonia.Input;
using global::Avalonia.Interactivity;
using global::Avalonia.Layout;
using global::AppShell.Avalonia.Controls.Sections;

public sealed class ShellNavigationViewTests
{
    [AvaloniaTheory]
    [InlineData(NavigationMenu.Rail, Dock.Left)]
    [InlineData(NavigationMenu.Sidebar, Dock.Right)]
    [InlineData(NavigationMenu.Tabs, Dock.Top)]
    [InlineData(NavigationMenu.Bar, Dock.Bottom)]
    [InlineData(NavigationMenu.Drawer, Dock.Left)]
    public async Task Menu_SelectsItemsWithoutChangingTheParentSection(NavigationMenu kind, Dock side)
    {
        // Arrange
        await using var f = new LayoutFixture();
        var menu = new ShellNavigationView { Menu = kind, Placement = side, Height = 180 };
        menu.ItemsSource = new[] { "Design", "Analysis", "Assembly" };
        menu.SelectedIndex = 0;
        f.Shell.Header = menu;
        f.Resize(780);
        var original = f.Main.CurrentPage;
        if (kind == NavigationMenu.Drawer)
        {
            Toggle(menu);
            f.Resize(780);
        }

        // Act
        var item = menu.ContainerFromIndex(1)!;
        var point = item.TranslatePoint(new Point(18, 18), f.Window)!.Value;
        f.Window.MouseDown(point, MouseButton.Left);
        f.Window.MouseUp(point, MouseButton.Left);
        f.Resize(780);

        // Assert
        menu.SelectedItem.Should().Be("Analysis");
        f.Shell.SelectedSection.Should().BeSameAs(f.Main);
        f.Main.CurrentPage.Should().BeSameAs(original);
        menu.GetVisualDescendants().OfType<ShellSection>().Should().BeEmpty();
        menu.GetVisualDescendants().OfType<DrawerPage>().Should().NotContain(p => p.IsOpen);
        var panel = (StackPanel)menu.ItemsPanelRoot!;
        panel.Orientation.Should().Be(side is Dock.Left or Dock.Right ? Orientation.Vertical : Orientation.Horizontal);
    }

    [AvaloniaFact]
    public async Task IndependentMenus_RespectOwnWidthsKeyboardAndOverflow()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var documents = new ShellNavigationView
        {
            Width = 270, ItemsSource = Enumerable.Range(1, 10).Select(n => $"Document {n}").ToArray(), SelectedIndex = 0
        };
        var tabs = new ShellNavigationView { ItemsSource = new[] { "Output", "Issues" }, SelectedIndex = 0 };
        documents.NavigationLayouts.Add(new NavigationLayout { Menu = NavigationMenu.Bar, Placement = Dock.Top });
        documents.NavigationLayouts.Add(new NavigationLayout
            { Menu = NavigationMenu.Tabs, MinWidth = 640, Placement = Dock.Top });
        f.Shell.Header = documents;
        f.Shell.Footer = tabs;
        f.Resize(1040);
        var initialMode = documents.Menu;
        var more = documents.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "PART_OverflowButton");
        more.IsEffectivelyVisible.Should().BeTrue();
        var last = (MenuItem)((MenuFlyout)more.Flyout!).Items[^1]!;

        // Act
        last.Command!.Execute(last.CommandParameter);
        tabs.ContainerFromIndex(0)!.Focus(NavigationMethod.Tab).Should().BeTrue();
        f.Window.KeyPress(Key.Right, RawInputModifiers.None, PhysicalKey.ArrowRight, null);
        documents.Width = 800;
        f.Resize(1040);

        // Assert
        initialMode.Should().Be(NavigationMenu.Bar);
        documents.Menu.Should().Be(NavigationMenu.Tabs);
        documents.SelectedItem.Should().Be("Document 10");
        tabs.SelectedItem.Should().Be("Issues");
        f.Shell.SelectedIndex.Should().Be(0);
    }

    [AvaloniaFact]
    public async Task Drawer_BackClosesOnlyTheIndependentMenu()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var menu = new ShellNavigationView { Menu = NavigationMenu.Drawer, ItemsSource = new[] { "One", "Two" } };
        ((ContentPage)f.Main.CurrentPage!).Content = menu;
        f.Resize(870);
        Toggle(menu);
        f.Resize(870);
        var drawer = menu.GetVisualDescendants().OfType<DrawerPage>().Single();
        drawer.IsOpen.Should().BeTrue();

        // Act
        var back = new RoutedEventArgs(TopLevel.BackRequestedEvent);
        f.Window.RaiseEvent(back);
        f.Resize(870);

        // Assert
        back.Handled.Should().BeTrue();
        drawer.IsOpen.Should().BeFalse();
        f.Shell.SelectedSection.Should().BeSameAs(f.Main);
    }

    private static void Toggle(ShellNavigationView view) =>
        view.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "PART_NavigationToggle")
            .RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
}

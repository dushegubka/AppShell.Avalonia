namespace AppShell.Avalonia.Tests.Controls.Workspace;

using AwesomeAssertions;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Tests.Controls.Layouts;
using global::Avalonia.Markup.Xaml.Styling;
using global::Avalonia.Controls.Presenters;
using global::Avalonia.Controls.Templates;
using global::Avalonia.Headless;
using global::Avalonia.Input;
using global::Avalonia.Interactivity;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;

public sealed class SecondaryMenuTests
{
    [AvaloniaTheory]
    [InlineData(Dock.Top)]
    [InlineData(Dock.Bottom)]
    public async Task Drawer_HeaderWithoutFixedHeight_ProvidesRoomForAllThreeItems(Dock side)
    {
        // Arrange
        await using var f = new LayoutFixture();
        var menu = new ShellNavigationView
        {
            Menu = NavigationMenu.Drawer, Placement = side, ItemsSource = new[] { "Design", "Analysis", "Results" }
        };
        f.Shell.Header = menu;
        f.Resize(780);

        // Act
        menu.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "PART_NavigationToggle")
            .RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        f.Resize(780);
        var drawer = menu.GetVisualDescendants().OfType<DrawerPage>().Single();
        foreach (var panel in drawer.GetVisualDescendants().OfType<Panel>())
        {
            panel.Transitions = null;
        }

        f.Resize(780);

        // Assert
        var item = menu.ContainerFromIndex(2)!;
        var end = item.TranslatePoint(new Point(0, item.Bounds.Height), drawer)!.Value;
        end.Y.Should().BeLessThanOrEqualTo(drawer.Bounds.Height);
        item.Bounds.Height.Should().BeGreaterThan(0);
        drawer.DrawerLength.Should().BeGreaterThan(130);
    }

    [AvaloniaFact]
    public async Task Overflow_DuplicateValues_SelectsTheActualHiddenEntry()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var menu = new ShellNavigationView
        {
            Width = 165,
            ItemsSource = new[] { "Same", "Two", "Three", "Four", "Same" },
            SelectedIndex = 1
        };
        f.Shell.Footer = menu;
        f.Resize(950);
        var more = menu.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "PART_OverflowButton");
        var last = (MenuItem)((MenuFlyout)more.Flyout!).Items[^1]!;

        // Act
        last.Command!.Execute(last.CommandParameter);

        // Assert
        menu.SelectedIndex.Should().Be(4);
        f.Shell.SelectedIndex.Should().Be(0);
    }

    [AvaloniaFact]
    public async Task ReplacingOpenDrawerTemplate_RemovesItsBackHandler()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var menu = new ShellNavigationView
            { Menu = NavigationMenu.Drawer, ItemsSource = new[] { "Design", "Analysis" } };
        f.Shell.Header = menu;
        f.Resize(830);
        menu.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "PART_NavigationToggle")
            .RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        f.Resize(830);
        f.Session.Navigation.CanGoBack.Should().BeTrue();

        // Act
        menu.Template = null;
        f.Resize(830);

        // Assert
        f.Session.Navigation.CanGoBack.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task NativeTabs_OverflowAndHiddenLabels_UseTheRealItemAndRestoreFocusability()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var menu = new ShellNavigationView { Width = 180, Menu = NavigationMenu.Bar, Labels = NavigationLabels.Never };
        var tabs = Enumerable.Range(1, 8).Select(i => new TabItem { Header = $"Part {i}", Icon = $"I{i}" }).ToArray();
        foreach (var item in tabs)
        {
            menu.Items.Add(item);
        }

        menu.SelectedIndex = 0;
        f.Shell.Footer = menu;
        f.Resize(820);
        var more = menu.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "PART_OverflowButton");
        var flyout = (MenuFlyout)more.Flyout!;
        flyout.Items.Should().NotBeEmpty();

        // Act
        var last = (MenuItem)flyout.Items[^1]!;
        last.Command!.Execute(last.CommandParameter);
        var hiddenFocusable = tabs[^1].Focusable;
        menu.Width = 750;
        f.Resize(820);

        // Assert
        last.Header.Should().Be("Part 8");
        menu.SelectedItem.Should().BeSameAs(tabs[^1]);
        hiddenFocusable.Should().BeFalse();
        tabs[^1].Focusable.Should().BeTrue();
        tabs[0].GetVisualDescendants().OfType<ContentPresenter>().Should()
            .Contain(p => Equals(p.Content, "I1") && p.IsEffectivelyVisible);
        tabs[0].GetVisualDescendants().OfType<ContentPresenter>().Should()
            .NotContain(p => Equals(p.Content, "Part 1") && p.IsEffectivelyVisible);
    }

    [AvaloniaFact]
    public async Task Drawer_HeaderInsideShell_HandlesBackBeforeCurrentPage()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var menu = new ShellNavigationView
            { Menu = NavigationMenu.Drawer, Placement = Dock.Left, ItemsSource = new[] { "Design", "Analysis" } };
        f.Shell.Header = menu;
        f.Resize(650);
        await f.Session.Navigation.PushAsync(new ShellPageRequest("detail")).WaitAsync(TimeSpan.FromSeconds(5));
        f.Resize(650);
        menu.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "PART_NavigationToggle")
            .RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        f.Resize(650);
        var drawer = menu.GetVisualDescendants().OfType<DrawerPage>().Single();

        // Act
        var result = await f.Session.Navigation.GoBackAsync().WaitAsync(TimeSpan.FromSeconds(5));
        f.Resize(650);

        // Assert
        result.Should().Be(NavigationResult.Completed);
        drawer.IsOpen.Should().BeFalse();
        f.Main.StackDepth.Should().Be(2);
    }

    [AvaloniaFact]
    public async Task Binding_SelectionAndItemTemplateSurviveResize()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var data = new[] { "Draft", "Reviewed" };
        var source = new ListBox { ItemsSource = data, SelectedIndex = 1 };
        var uri = new Uri("avares://AppShell.Avalonia.Tests/Controls/Workspace/Workspace.axaml");
        var template = (IDataTemplate)new ResourceInclude(uri) { Source = uri }.Loaded["BoundMenu"]!;
        var menu = (ShellNavigationView)template.Build(source)!;
        menu.DataContext = source;
        menu.ItemTemplate = new FuncDataTemplate<string>((title, _) => new TextBlock { Text = title + "!" });
        f.Shell.Header = menu;
        f.Resize(600);
        var initial = menu.SelectedItem;
        var tab = menu.ContainerFromIndex(0)!;

        // Act
        var point = tab.TranslatePoint(new Point(18, 18), f.Window)!.Value;
        f.Window.MouseDown(point, MouseButton.Left);
        f.Window.MouseUp(point, MouseButton.Left);
        f.Resize(950);

        // Assert
        initial.Should().Be("Reviewed");
        menu.GetVisualDescendants().OfType<TextBlock>().Should().Contain(t => t.Text == "Draft!");
        source.SelectedItem.Should().Be("Draft");
        f.Shell.SelectedSection.Should().BeSameAs(f.Main);
    }
}

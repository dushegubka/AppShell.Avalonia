namespace AppShell.Avalonia.Tests.Controls.Workspace;

using AwesomeAssertions;
using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Tests.Controls.Layouts;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Controls.Templates;
using global::Avalonia.Interactivity;

public sealed class MenuPresentationTests
{
    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task HidingOpenMenu_ReleasesShellBack(bool hideParent)
    {
        // Arrange
        await using var f = new LayoutFixture();
        var menu = new ShellNavigationView { Menu = NavigationMenu.Drawer, ItemsSource = new[] { "One", "Two" } };
        var wrapper = new Border { Child = menu };
        f.Shell.Header = wrapper;
        f.Resize(780);
        menu.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "PART_NavigationToggle")
            .RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        f.Resize(780);
        f.Session.Navigation.CanGoBack.Should().BeTrue();

        // Act
        Control hidden = hideParent ? wrapper : menu;
        hidden.IsVisible = false;
        f.Resize(780);

        // Assert
        f.Session.Navigation.CanGoBack.Should().BeFalse();
        menu.GetVisualDescendants().OfType<DrawerPage>().Should().NotContain(d => d.IsOpen);
    }

    [AvaloniaFact]
    public async Task Overflow_DataTemplate_FollowsDisplayedItemAndLayout()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var normal = new FuncDataTemplate<string>((title, _) => new TextBlock { Text = title + "!" });
        var compact = new FuncDataTemplate<string>((title, _) => new TextBlock { Text = title + "?" });
        var menu = new ShellNavigationView
        {
            ItemsSource = new[] { "Document one", "Document two", "Document three", "Document four" },
            Width = 165, ItemTemplate = normal
        };
        menu.NavigationLayouts.Add(new NavigationLayout { ItemTemplate = compact });
        f.Shell.Header = menu;
        f.Resize(840);
        var more = menu.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "PART_OverflowButton");
        var flyout = (MenuFlyout)more.Flyout!;
        var template = ((MenuItem)flyout.Items[^1]!).HeaderTemplate;

        // Act
        menu.NavigationLayouts.Clear();
        f.Resize(840);

        // Assert
        template.Should().BeSameAs(compact);
        var last = (MenuItem)flyout.Items[^1]!;
        last.HeaderTemplate.Should().BeSameAs(normal);
        last.Header.Should().Be("Document four");
    }

    [AvaloniaFact]
    public async Task HeaderedItem_DefaultHeaderSurvivesContainerPreparation()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var item = new HeaderedContentControl { Header = "Title" };
        var menu = new ShellNavigationView { ItemsSource = new[] { item } };
        f.Shell.Header = menu;

        // Act
        f.Resize(810);

        // Assert
        ((TabItem)menu.ContainerFromIndex(0)!).Header.Should().Be("Title");
    }
}

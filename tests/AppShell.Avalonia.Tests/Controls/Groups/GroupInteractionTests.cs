namespace AppShell.Avalonia.Tests.Controls.Groups;

using AwesomeAssertions;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Headless;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Input;
using global::Avalonia.Interactivity;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Controls.Sections;
using global::AppShell.Avalonia.Navigation.Sections;
using global::AppShell.Avalonia.Tests.Controls.Layouts;

public sealed class GroupInteractionTests
{
    [AvaloniaFact]
    public async Task More_LeftArrowSkipsDisabledGroupBeforeOverflow()
    {
        // Arrange
        await using var f = new LayoutFixture();
        f.Shell.NavigationMenu = NavigationMenu.Tabs;
        f.Shell.TabStripPlacement = Dock.Top;
        f.Other.Group = new SectionGroup { Header = "Disabled", IsEnabled = false };
        for (var index = 1; index <= 5; index++)
        {
            f.Shell.Items.Add(new ShellSection { Header = $"Extra{index}", Content = new ContentPage() });
        }

        f.Resize(340);
        var more = f.Shell.GetVisualDescendants().OfType<Button>()
            .Single(button => button.Name == "PART_OverflowButton" && button.IsEffectivelyVisible);
        var first = Find(f.Shell, f.Shell.NavigationTree[0]);
        var disabled = Find(f.Shell, f.Shell.NavigationTree[1]);
        disabled.IsEffectivelyEnabled.Should().BeFalse();
        disabled.Focusable.Should().BeTrue();
        Find(f.Shell, f.Shell.NavigationTree[2]).Focusable.Should().BeFalse();
        more.Focus(NavigationMethod.Tab).Should().BeTrue();

        // Act
        f.Window.KeyPress(Key.Left, RawInputModifiers.None, PhysicalKey.ArrowLeft, null);
        f.Resize(340);

        // Assert
        f.Window.FocusManager.GetFocusedElement().Should().BeSameAs(first);
        f.Shell.SelectedSection.Should().BeSameAs(f.Main);
    }

    [AvaloniaFact]
    public async Task More_OffersWholeGroupsAndIndicatesTheActiveBranch()
    {
        // Arrange
        await using var f = new LayoutFixture();
        f.Shell.NavigationMenu = NavigationMenu.Bar;
        f.Shell.TabStripPlacement = Dock.Bottom;
        f.Main.Header = "Very long item before group";
        f.Other.Group = new SectionGroup { Header = "Additional destinations" };
        f.Resize(138);
        var group = f.Shell.NavigationTree.Last();
        var more = f.Shell.GetVisualDescendants().OfType<Button>()
            .Single(button => button.Name == "PART_OverflowButton" && button.IsEffectivelyVisible);

        // Act
        Click(more);
        f.Resize(138);
        var popup = (Flyout)FlyoutBase.GetAttachedFlyout(more)!;
        Click(Find((Control)popup.Content!, group));
        f.Resize(138);
        Click(Find((Control)popup.Content!, group.Children.Single()));
        f.Resize(138);

        // Assert
        popup.IsOpen.Should().BeFalse();
        more.Classes.Should().Contain("active-section");
        f.Shell.ActiveItem.Should().BeSameAs(f.Other);
        f.Shell.ShellNavigation.CanGoBack.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task RepeatedResize_WithControlIcons_KeepsTheStackAndRestoresInlineSelection()
    {
        // Arrange
        await using var f = new LayoutFixture();
        f.Main.Icon = new Border { Width = 19, Height = 19 };
        f.Other.Icon = new Border { Width = 16, Height = 16 };
        var group = new SectionGroup { Header = "People", Icon = new Border { Width = 17, Height = 17 } };
        f.Other.Group = group;
        f.Shell.NavigationLayouts.Add(new NavigationLayout());
        f.Shell.NavigationLayouts.Add(new NavigationLayout
            { MinWidth = 540, Menu = NavigationMenu.Drawer, Placement = Dock.Left });
        f.Shell.NavigationLayouts.Add(new NavigationLayout
            { MinWidth = 720, Menu = NavigationMenu.Tabs, Placement = Dock.Top });
        f.Shell.NavigationLayouts.Add(new NavigationLayout
            { MinWidth = 880, Menu = NavigationMenu.Rail, Placement = Dock.Right });
        f.Shell.NavigationLayouts.Add(new NavigationLayout
            { MinWidth = 1100, Menu = NavigationMenu.Sidebar, Placement = Dock.Left });
        f.Resize(400);
        var initial = f.Shell.NavigationTree;
        await f.Session.Navigation.SelectSectionAsync(new ShellSectionId("team")).WaitAsync(TimeSpan.FromSeconds(2));
        var details = new ContentPage();
        await f.Other.PushAsync(details, null).WaitAsync(TimeSpan.FromSeconds(2));

        // Act
        foreach (var width in new[] { 1100, 900, 760, 560, 400, 1120 })
        {
            f.Resize(width);
        }

        // Assert
        f.Shell.NavigationTree.Should().BeSameAs(initial);
        Find(f.Shell, initial.Last().Children.Single()).Classes.Should().Contain("active");
        f.Other.CurrentPage.Should().BeSameAs(details);
        f.Other.StackDepth.Should().Be(2);
        f.Shell.SelectedSection.Should().BeSameAs(f.Other);
        ((Control)f.Other.Icon!).IsEffectivelyVisible.Should().BeTrue();
    }

    [AvaloniaFact]
    public async Task Drawer_ClickOpensBranch_ThenCommitsAndDismissesOnlyOnSelection()
    {
        // Arrange
        await using var f = new LayoutFixture();
        f.Other.Group = new SectionGroup { Header = "People" };
        f.Shell.NavigationMenu = NavigationMenu.Drawer;
        f.Shell.TabStripPlacement = Dock.Left;
        f.Resize(570);
        var drawer = f.Shell.GetVisualDescendants().OfType<DrawerPage>().Single();
        Click(f.Shell.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "PART_NavigationToggle"));
        f.Resize(570);

        // Act
        var root = f.Shell.NavigationTree.Last();
        Click(Find(drawer, root));
        f.Resize(570);
        var open = drawer.IsOpen;
        Click(Find(drawer, root.Children.Single()));
        f.Resize(570);

        // Assert
        open.Should().BeTrue();
        drawer.IsOpen.Should().BeFalse();
        f.Shell.SelectedSection.Should().BeSameAs(f.Other);
    }

    [AvaloniaFact]
    public async Task ArrowKeys_HorizontalGroupsFocusWithoutOpening_LeafActivates()
    {
        // Arrange
        await using var f = new LayoutFixture();
        f.Shell.NavigationMenu = NavigationMenu.Tabs;
        f.Shell.TabStripPlacement = Dock.Top;
        f.Shell.Items.Add(new ShellSection
        {
            Header = "Reports", Group = new SectionGroup { Header = "Analytics" }, Content = new ContentPage()
        });
        f.Resize(760);
        Find(f.Shell, f.Shell.NavigationTree[0]).Focus(NavigationMethod.Tab).Should().BeTrue();

        // Act
        f.Window.KeyPress(Key.Right, RawInputModifiers.None, PhysicalKey.ArrowRight, null);
        f.Resize(760);
        var selected = f.Shell.ActiveItem;
        f.Window.KeyPress(Key.Right, RawInputModifiers.None, PhysicalKey.ArrowRight, null);
        f.Resize(760);

        // Assert
        selected.Should().BeSameAs(f.Other);
        f.Shell.ActiveItem.Should().BeSameAs(f.Other);
        f.Window.FocusManager.GetFocusedElement().Should().BeSameAs(Find(f.Shell, f.Shell.NavigationTree[2]));
        f.Shell.ShellNavigation.CanGoBack.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task More_OverflowedLeafWithVisualBadge_OnlyShowsOneInstanceOfTheBadge()
    {
        // Arrange
        await using var f = new LayoutFixture();
        f.Other.Group = new SectionGroup { Header = "Reports" };
        var section = new ShellSection { Header = "Alerts", Content = new ContentPage(), Badge = new Border() };
        f.Shell.Items.Add(section);
        f.Shell.NavigationMenu = NavigationMenu.Bar;
        f.Resize(112);
        var more = f.Shell.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "PART_OverflowButton");

        // Act
        Click(more);
        f.Resize(112);
        var popup = (Flyout)FlyoutBase.GetAttachedFlyout(more)!;
        Click(Find((Control)popup.Content!, f.Shell.NavigationTree.Last()));
        f.Resize(112);

        // Assert
        f.Shell.ActiveItem.Should().BeSameAs(section);
        popup.IsOpen.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task ReassignGroup_WhileOpen_DetachesPopupAndRestoresFlatIcons()
    {
        // Arrange
        await using var f = new LayoutFixture();
        f.Other.Icon = new Border { Width = 16, Height = 16 };
        f.Shell.NavigationMenu = NavigationMenu.Bar;
        f.Resize(460);
        var current = f.Main.CurrentPage;
        f.Other.Group = new SectionGroup { Header = "Search" };
        f.Resize(460);
        var anchor = Find(f.Shell, f.Shell.NavigationTree.Last());
        Click(anchor);
        f.Resize(460);
        var popup = (Flyout)FlyoutBase.GetAttachedFlyout(anchor)!;

        // Act
        f.Other.Group = null;
        f.Resize(460);

        // Assert
        popup.IsOpen.Should().BeFalse();
        f.Shell.ShellNavigation.CanGoBack.Should().BeFalse();
        f.Main.CurrentPage.Should().BeSameAs(current);
        ((Control)f.Other.Icon!).IsEffectivelyVisible.Should().BeTrue();
        f.Shell.ContainerFromIndex(1).Should().BeAssignableTo<TabItem>();
    }

    private static Button Find(Control host, NavigationNode node) =>
        host.GetVisualDescendants().OfType<Button>()
            .Single(b => b.IsEffectivelyVisible && ReferenceEquals(b.DataContext, node));

    private static void Click(Button button) => button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
}

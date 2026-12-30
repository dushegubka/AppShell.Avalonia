namespace AppShell.Avalonia.Tests.Controls.Layouts;

using AwesomeAssertions;
using global::Avalonia;
using global::Avalonia.Automation;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Presenters;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Headless;
using global::Avalonia.Threading;
using global::Avalonia.Interactivity;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Controls.Sections;

public sealed class NavigationLauncherTests
{
    [AvaloniaTheory]
    [InlineData(NavigationMenu.DualRail)]
    [InlineData(NavigationMenu.MegaMenu)]
    public async Task BranchHeading_OnlyTracksNameWhileAttached(NavigationMenu menu)
    {
        await using var f = new LayoutFixture();
        var root = new SectionGroup { Header = "Root" };
        var group = new SectionGroup { Header = "Library", Parent = menu == NavigationMenu.MegaMenu ? root : null };
        f.Main.Group = group;
        f.Shell.NavigationLayouts.Add(new NavigationLayout { Menu = menu, Width = 280 });
        f.Resize(900);
        Control surface = f.Shell;
        if (menu == NavigationMenu.MegaMenu)
        {
            var button = surface.GetVisualDescendants().OfType<Button>()
                .Single(b => ReferenceEquals(b.DataContext, f.Shell.NavigationTree.First(n => n.Group == root)));
            Click(button);
            f.Resize(900);
            surface = (Control)((Flyout)FlyoutBase.GetAttachedFlyout(button)!).Content!;
        }

        var panel = (StackPanel)surface.GetVisualDescendants().OfType<TreeView>().Single().Parent!;
        var title = panel.Children[0];
        object? Label() => title is TextBlock text ? text.Text : ((ContentPresenter)title).Content;
        for (var i = 0; i < 3; i++)
        {
            panel.Children.Remove(title);
            group.Header = $"Detached {i}";
            Assert.Null(Label());
            panel.Children.Insert(0, title);
            Assert.Equal(group.Header, Label());
            group.Header = $"Active {i}";
            Assert.Equal(group.Header, Label());
        }
    }

    [AvaloniaFact]
    public async Task DualRail_SwitchingGroups_ReleasesRetiredTreesWithLiveRootButtons()
    {
        await using var f = new LayoutFixture();
        f.Main.Group = new SectionGroup { Header = "Library" };
        f.Other.Group = new SectionGroup { Header = "People" };
        f.Shell.NavigationLayouts.Add(new NavigationLayout
            { Menu = NavigationMenu.DualRail, Placement = Dock.Left, Width = 280 });
        f.Resize(900);
        var buttons = f.Shell.NavigationTree.Select(node => f.Shell.GetVisualDescendants()
            .OfType<Button>().Single(b => ReferenceEquals(b.DataContext, node))).ToArray();
        var retired = new List<WeakReference>();
        for (var i = 0; i < 8; i++)
        {
            retired.Add(Switch(f, buttons[(i + 1) % 2]));
            AvaloniaHeadlessPlatform.ForceRenderTimerTick(2);
            Dispatcher.UIThread.RunJobs();
        }

        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        Assert.All(retired, tree => Assert.False(tree.IsAlive));
        Assert.All(buttons, button => Assert.True(button.IsAttachedToVisualTree()));
        GC.KeepAlive(f.Shell);
    }

    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    private static WeakReference Switch(LayoutFixture f, Button button)
    {
        var tree = f.Shell.GetVisualDescendants().OfType<TreeView>().Single();
        Click(button);
        f.Resize(900);
        Assert.False(tree.IsAttachedToVisualTree());
        return new WeakReference(tree);
    }

    [AvaloniaFact]
    public async Task Launcher_FindsNestedSectionWithoutSwitchingUntilSelection()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var (open, drawer) = OpenLauncher(f);
        var search = drawer.GetVisualDescendants().OfType<TextBox>().Single();

        // Act
        search.Text = "TEA";
        f.Resize(800);
        var matches = drawer.GetVisualDescendants().OfType<Button>()
            .Where(b => b.IsEffectivelyVisible && b.DataContext is NavigationNode).ToArray();
        var before = f.Shell.SelectedSection;
        Click(matches.Single());
        f.Resize(800);

        // Assert
        AutomationProperties.GetName(search).Should().NotBeNullOrEmpty();
        before.Should().BeSameAs(f.Main);
        f.Shell.SelectedSection.Should().BeSameAs(f.Other);
        drawer.IsOpen.Should().BeFalse();
        Click(open);
        f.Resize(800);
        search.Text.Should().BeNullOrEmpty();
        drawer.GetVisualDescendants().OfType<Button>().Count(b => b.IsEffectivelyVisible &&
                                                                  b.DataContext is NavigationNode).Should().Be(2);
    }

    [AvaloniaFact]
    public async Task Launcher_ChangingSectionNames_ReappliesTheCurrentQuery()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var (_, drawer) = OpenLauncher(f);
        var search = drawer.GetVisualDescendants().OfType<TextBox>().Single();
        search.Text = " TEA ";
        f.Resize(800);
        var tiles = drawer.GetVisualDescendants().OfType<Button>()
            .Where(button => button.DataContext is NavigationNode).ToArray();
        tiles.Single(tile => tile.IsEffectivelyVisible).DataContext.Should()
            .BeSameAs(f.Shell.NavigationTree.Last().Children.Single());

        // Act
        f.Other.Header = "Costs";
        f.Main.Header = "Team Alpha";
        f.Resize(800);

        // Assert
        var match = tiles.Single(tile => tile.IsEffectivelyVisible);
        AutomationProperties.GetName(match).Should().Be("Team Alpha");
        f.Shell.SelectedSection.Should().BeSameAs(f.Main);
    }

    [AvaloniaFact]
    public async Task DualRail_ShowsBranchNameWhenBrowsingUnselectedGroup()
    {
        // Arrange
        await using var f = new LayoutFixture();
        f.Main.Group = new SectionGroup { Header = "Library" };
        f.Other.Group = new SectionGroup { Header = "People" };
        f.Shell.NavigationLayouts.Add(new NavigationLayout
        {
            Menu = NavigationMenu.DualRail, Placement = Dock.Left, Labels = NavigationLabels.Never, Width = 280
        });
        f.Resize(900);
        var group = f.Shell.NavigationTree.Last();
        var anchor = f.Shell.GetVisualDescendants().OfType<Button>().Single(b => b.DataContext == group);

        // Act
        Click(anchor);
        f.Resize(900);
        var leaf = f.Shell.GetVisualDescendants().OfType<Button>()
            .Single(b => b.DataContext == group.Children.Single());

        // Assert
        f.Shell.SelectedSection.Should().BeSameAs(f.Main);
        var heading = f.Shell.GetVisualDescendants().OfType<TextBlock>()
            .Single(t => t.Text == "People" && t.IsEffectivelyVisible && t.TranslatePoint(default, leaf)!.Value.Y < 0);
        heading.TranslatePoint(default, anchor)!.Value.X.Should().BeGreaterThan(anchor.Bounds.Width);
    }

    [AvaloniaFact]
    public async Task DualRail_RenameWhileBrowsing_UpdatesBothLabels()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var group = new SectionGroup { Header = "Legacy" };
        f.Main.Group = group;
        f.Shell.NavigationLayouts.Add(new NavigationLayout
        {
            Menu = NavigationMenu.DualRail, Placement = Dock.Left, Width = 280
        });
        f.Resize(900);

        // Act
        group.Header = "Work";
        f.Resize(900);

        // Assert
        f.Shell.GetVisualDescendants().OfType<TextBlock>()
            .Count(t => t.Text == "Work" && t.IsEffectivelyVisible).Should().Be(2);
    }

    [AvaloniaTheory]
    [InlineData(NavigationMenu.DualRail)]
    [InlineData(NavigationMenu.Tree)]
    [InlineData(NavigationMenu.Accordion)]
    public async Task NarrowColumn_LongTitle_WrapsAtTheAvailableWidth(NavigationMenu kind)
    {
        // Arrange
        await using var f = new LayoutFixture();
        f.Main.Group = new SectionGroup { Header = "Tools" };
        f.Main.Header = "Inspect the current navigation details";
        f.Shell.NavigationLayouts.Add(new NavigationLayout
        {
            Menu = kind, Placement = Dock.Left, Width = 242
        });

        // Act
        f.Resize(940);
        var title = f.Shell.GetVisualDescendants().OfType<TextBlock>()
            .Single(t => t.Text == (string)f.Main.Header && t.IsEffectivelyVisible);

        // Assert
        title.Bounds.Height.Should().BeGreaterThan(title.FontSize * 1.8);
    }

    private static (Button Open, DrawerPage Drawer) OpenLauncher(LayoutFixture f)
    {
        f.Shell.Resources["AppShell.TopDrawerSlideDuration"] = TimeSpan.Zero;
        f.Other.Group = new SectionGroup { Header = "Workspace" };
        f.Shell.NavigationLayouts.Add(new NavigationLayout { Menu = NavigationMenu.Launcher, Placement = Dock.Top });
        f.Resize(800);
        var open = f.Shell.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "PART_NavigationToggle");
        Click(open);
        f.Resize(800);
        var drawer = f.Shell.GetVisualDescendants().OfType<DrawerPage>().Single();
        return (open, drawer);
    }

    private static void Click(Button button) => button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
}

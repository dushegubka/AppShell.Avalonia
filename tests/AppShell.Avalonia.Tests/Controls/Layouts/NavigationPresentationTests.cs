namespace AppShell.Avalonia.Tests.Controls.Layouts;

using AwesomeAssertions;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Headless;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Input;
using global::Avalonia.Interactivity;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Controls.Sections;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;

public sealed class NavigationPresentationTests
{
    [AvaloniaFact]
    public async Task Dock_OverlaysBottomEdgeWithoutResizingPage()
    {
        // Arrange
        await using var f = new LayoutFixture();
        f.Shell.NavigationLayouts.Add(new NavigationLayout { Menu = NavigationMenu.Dock });
        f.Resize(640);
        var page = f.Main.CurrentPage!;
        var surface = f.Shell.GetVisualDescendants().OfType<Border>().Single(x => x.Name == "PART_NavigationSurface");

        // Act
        var position = surface.TranslatePoint(default, page)!.Value;

        // Assert
        position.Y.Should().BeLessThan(page.Bounds.Height);
        position.Y.Should().BeGreaterThan(page.Bounds.Height / 2);
        surface.Bounds.Width.Should().BeLessThan(f.Shell.Bounds.Width);
        f.Main.Bounds.Height.Should().BeApproximately(f.Shell.Bounds.Height, 1);
    }

    [AvaloniaFact]
    public async Task Segmented_SelectsEqualWidthSegments()
    {
        // Arrange
        await using var f = new LayoutFixture();
        f.Other.Header = "Longer label";
        f.Shell.NavigationLayouts.Add(new NavigationLayout { Menu = NavigationMenu.Segmented, Placement = Dock.Top });
        f.Resize(840);
        var first = (TabItem)f.Shell.ContainerFromIndex(0)!;
        var second = (TabItem)f.Shell.ContainerFromIndex(1)!;

        // Act
        Tap(f, second);

        // Assert
        f.Shell.SelectedSection.Should().BeSameAs(f.Other);
        second.Bounds.Width.Should().BeApproximately(first.Bounds.Width, 1);
        second.IsSelected.Should().BeTrue();
    }

    [AvaloniaTheory]
    [InlineData(NavigationMenu.Tree, true)]
    [InlineData(NavigationMenu.Accordion, false)]
    public async Task Branches_ExpandIndependentlyOnlyInTree(NavigationMenu menu, bool keepFirst)
    {
        // Arrange
        await using var f = new LayoutFixture();
        f.Main.Group = new SectionGroup { Header = "First" };
        f.Other.Group = new SectionGroup { Header = "Second" };
        f.Shell.NavigationLayouts.Add(new NavigationLayout { Menu = menu, Placement = Dock.Left });
        f.Resize(850);
        var first = f.Shell.NavigationTree[0];
        var second = f.Shell.NavigationTree[1];

        // Act
        Click(Row(f.Shell, second));
        f.Resize(850);

        // Assert
        first.IsExpanded.Should().Be(keepFirst);
        second.IsExpanded.Should().BeTrue();
        f.Shell.SelectedSection.Should().BeSameAs(f.Main);
        Click(Row(f.Shell, second.Children.Single()));
        f.Resize(850);
        f.Shell.SelectedSection.Should().BeSameAs(f.Other);
    }

    [AvaloniaFact]
    public async Task Stepper_LabelsStepsInOrderAndKeepsSelectionAfterRefusal()
    {
        // Arrange
        await using var f = new LayoutFixture();
        f.Shell.NavigationLayouts.Add(new NavigationLayout { Menu = NavigationMenu.Stepper, Placement = Dock.Top });
        f.Resize(800);
        await f.Session.Navigation.PushAsync(new ShellPageContent("draft", CanLeaveAsync: _ =>
            ValueTask.FromResult(false))).WaitAsync(TimeSpan.FromSeconds(5));

        // Act
        var next = Row(f.Shell, f.Shell.NavigationTree.Last());
        Click(next);
        f.Resize(800);

        // Assert
        f.Shell.SelectedSection.Should().BeSameAs(f.Main);
        next.GetVisualDescendants().OfType<TextBlock>().Should().Contain(t => t.Text == "2");
        Row(f.Shell, f.Shell.NavigationTree.First()).Classes.Should().Contain("active");
    }

    [AvaloniaTheory]
    [InlineData(NavigationMenu.Grid)]
    [InlineData(NavigationMenu.Launcher)]
    public async Task Tiles_RenderMultipleColumnsAndSelectByTouch(NavigationMenu kind)
    {
        // Arrange
        await using var f = new LayoutFixture();
        f.Shell.Resources["AppShell.TopDrawerSlideDuration"] = TimeSpan.Zero;
        f.Shell.NavigationLayouts.Add(new NavigationLayout { Menu = kind, Placement = Dock.Top });
        f.Resize(800);
        if (kind == NavigationMenu.Launcher)
        {
            Click(Buttons(f.Shell).Single(b => b.Name == "PART_NavigationToggle"));
            f.Resize(800);
        }

        var first = Row(f.Shell, f.Shell.NavigationTree.First());
        var second = Row(f.Shell, f.Shell.NavigationTree.Last());

        // Act
        Tap(f, second);

        // Assert
        second.Bounds.X.Should().BeGreaterThan(first.Bounds.X);
        f.Shell.SelectedSection.Should().BeSameAs(f.Other);
        f.Shell.GetVisualDescendants().OfType<DrawerPage>().Should().NotContain(x => x.IsOpen);
    }

    [AvaloniaFact]
    public async Task DualRail_OpensBranchInSecondColumnBeforeNavigating()
    {
        // Arrange
        await using var f = new LayoutFixture();
        f.Main.Group = new SectionGroup { Header = "One" };
        f.Other.Group = new SectionGroup { Header = "Two" };
        f.Shell.NavigationLayouts.Add(new NavigationLayout { Menu = NavigationMenu.DualRail, Placement = Dock.Left });
        f.Resize(960);
        var branch = f.Shell.NavigationTree.Last();

        // Act
        var parent = Row(f.Shell, branch);
        Click(parent);
        f.Resize(960);
        var child = Row(f.Shell, branch.Children.Single());

        // Assert
        f.Shell.SelectedSection.Should().BeSameAs(f.Main);
        child.TranslatePoint(default, parent)!.Value.X.Should().BeGreaterThan(0);
        Tap(f, child);
        f.Shell.SelectedSection.Should().BeSameAs(f.Other);
    }

    [AvaloniaTheory]
    [InlineData(NavigationMenu.Radial)]
    [InlineData(NavigationMenu.MegaMenu)]
    public async Task Popup_UsesDistinctPositionsAndClosesBeforePage(NavigationMenu kind)
    {
        // Arrange
        await using var f = new LayoutFixture();
        var root = kind == NavigationMenu.MegaMenu ? new SectionGroup { Header = "Workspace" } : null;
        f.Main.Group = f.Other.Group = root;
        f.Shell.Items.Add(new ShellSection { Id = "docs", Group = root, Header = "Docs", Content = new ContentPage() });
        f.Shell.NavigationLayouts.Add(new NavigationLayout { Menu = kind, Placement = Dock.Top });
        f.Resize(940);
        await f.Session.Navigation.PushAsync(new ShellPageRequest("detail")).WaitAsync(TimeSpan.FromSeconds(5));
        var button = root is null
            ? Buttons(f.Shell).Single(x => x.Name == "PART_MenuLauncher")
            : Row(f.Shell, f.Shell.NavigationTree.Single());

        // Act
        Click(button);
        f.Resize(940);
        var popup = (Flyout)FlyoutBase.GetAttachedFlyout(button)!;
        var surface = (Control)popup.Content!;
        var points = Buttons(surface).Where(b => b.DataContext is NavigationNode)
            .Select(b => b.TranslatePoint(default, surface)!.Value).ToArray();
        var back = await f.Session.Navigation.GoBackAsync().WaitAsync(TimeSpan.FromSeconds(5));

        // Assert
        points.Should().HaveCount(3);
        points.Select(p => p.X).Distinct().Count().Should().BeGreaterThan(1);
        if (kind == NavigationMenu.Radial)
        {
            points.Select(p => p.Y).Distinct().Count().Should().BeGreaterThan(1);
            surface.GetVisualDescendants().OfType<Canvas>().Single().Children.OfType<Button>()
                .Should().ContainSingle(b => b.Name == "PART_RadialCenter");
        }

        back.Should().Be(NavigationResult.Completed);
        popup.IsOpen.Should().BeFalse();
        f.Main.StackDepth.Should().Be(2);
    }

    [AvaloniaFact]
    public async Task Resize_AllModes_KeepExistingPagesAttached()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var menus = Enum.GetValues<NavigationMenu>();
        for (var i = 0; i < menus.Length; i++)
        {
            f.Shell.NavigationLayouts.Add(new NavigationLayout
            {
                MinWidth = 350 + i * 40, Menu = menus[i],
                Placement = menus[i] is NavigationMenu.Tree or NavigationMenu.DualRail or NavigationMenu.Accordion
                    ? Dock.Left
                    : Dock.Top
            });
        }

        f.Main.Icon = new Border { Width = 16, Height = 16 };
        f.Other.Group = new SectionGroup { Header = "Tools" };
        f.Resize(350);
        var page = f.Main.CurrentPage!;
        var tree = f.Shell.NavigationTree;
        var detached = 0;
        page.DetachedFromVisualTree += (_, _) => detached++;

        // Act
        for (var repeat = 0; repeat < 3; repeat++)
        {
            for (var index = 0; index < menus.Length; index++)
            {
                f.Resize(350 + index * 40);
                f.Shell.NavigationMenu.Should().Be(menus[index]);
            }
        }

        // Assert
        detached.Should().Be(0);
        f.Main.CurrentPage.Should().BeSameAs(page);
        f.Shell.NavigationTree.Should().BeSameAs(tree);
    }

    private static void Tap(LayoutFixture f, Control item)
    {
        AvaloniaHeadlessPlatform.ForceRenderTimerTick(2);
        var start = item.TranslatePoint(new Rect(item.Bounds.Size).Center, f.Window)!.Value;
        f.Window.InputHitTest(start).Should().NotBeNull();
        using var pointer = f.Window.TouchBegin(start);
        f.Window.TouchEnd(pointer, start);
        f.Resize(f.Shell.Bounds.Width);
    }

    private static void Click(Button button) => button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

    private static IEnumerable<Button> Buttons(Control root) => root.GetVisualDescendants().OfType<Button>();

    private static Button Row(Control root, NavigationNode node) => Buttons(root)
        .Single(b => ReferenceEquals(b.DataContext, node));
}

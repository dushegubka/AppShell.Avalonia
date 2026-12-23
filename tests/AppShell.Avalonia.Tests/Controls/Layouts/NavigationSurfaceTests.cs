namespace AppShell.Avalonia.Tests.Controls.Layouts;

using AwesomeAssertions;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Controls.Templates;
using global::Avalonia.Headless;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Input;
using global::Avalonia.Interactivity;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Controls.Sections;
using global::AppShell.Avalonia.Tests.Platform;

public sealed class NavigationSurfaceTests
{
    [AvaloniaFact]
    public async Task Dock_ChangingEdgeDirectly_ReanchorsExistingSurface()
    {
        // Arrange
        await using var f = new LayoutFixture();
        f.Shell.NavigationMenu = NavigationMenu.Dock;
        f.Shell.TabStripPlacement = Dock.Top;
        f.Resize(780);
        var surface = Surface(f);
        var first = surface.TranslatePoint(default, f.Shell)!.Value;

        // Act
        f.Shell.TabStripPlacement = Dock.Bottom;
        f.Resize(780);

        // Assert
        surface.TranslatePoint(default, f.Shell)!.Value.Y.Should().BeGreaterThan(first.Y + 200);
        Surface(f).Should().BeSameAs(surface);
    }

    [AvaloniaFact]
    public async Task Grid_ManyRows_PreservesPageSpaceAndScrollsWithinItsArea()
    {
        // Arrange
        await using var f = new LayoutFixture();
        AddSections(f);
        f.Shell.NavigationLayouts.Add(new NavigationLayout { Menu = NavigationMenu.Grid, Placement = Dock.Top });

        // Act
        f.Resize(340);
        var scroll = Surface(f).GetVisualDescendants().OfType<ScrollViewer>()
            .Single(s => s.Name == "PART_NavigationScroll");

        // Assert
        f.Main.Bounds.Height.Should().BeGreaterThanOrEqualTo(f.Shell.Bounds.Height / 2);
        scroll.Extent.Height.Should().BeGreaterThan(scroll.Viewport.Height);
        f.Shell.NavigationLayouts[0] = new NavigationLayout { Menu = NavigationMenu.Bar };
        f.Resize(340);
        double.IsPositiveInfinity(Surface(f).MaxHeight).Should().BeTrue();
    }

    [AvaloniaTheory]
    [InlineData(PointerType.Pen)]
    [InlineData(PointerType.Touch)]
    public async Task Presenter_GroupedOverflow_RetainsPanelAndOpensOnContact(PointerType type)
    {
        // Arrange
        await using var f = new LayoutFixture();
        AddSections(f);
        f.Other.Group = new SectionGroup { Header = "People" };
        var presenter = new NavigationItemsPresenter();
        f.Shell.NavigationLayouts.Add(new NavigationLayout
        {
            MenuTemplate = new FuncDataTemplate<AppShell>((_, _) => presenter)
        });
        f.Resize(340);
        var panel = (StackPanel)presenter.Child!;
        var button = panel.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "PART_OverflowButton");
        presenter.Spacing = 7;
        f.Resize(350);
        AvaloniaHeadlessPlatform.ForceRenderTimerTick(2);
        var point = button.TranslatePoint(new Rect(button.Bounds.Size).Center, f.Window)!.Value;

        // Act
        if (type == PointerType.Touch)
        {
            using var touch = f.Window.TouchBegin(point);
            f.Window.TouchEnd(touch, point);
        }
        else
        {
            PenInput.Drag(f.Window, point, default);
        }

        f.Resize(350);

        // Assert
        presenter.Child.Should().BeSameAs(panel);
        panel.Spacing.Should().Be(7);
        FlyoutBase.GetAttachedFlyout(button)!.IsOpen.Should().BeTrue();
        f.Shell.SelectedSection.Should().BeSameAs(f.Main);
    }

    [AvaloniaTheory]
    [InlineData(NavigationMenu.MegaMenu)]
    [InlineData(NavigationMenu.Radial)]
    public async Task Flyout_GroupedDestinations_SelectExistingSectionAndClose(NavigationMenu kind)
    {
        // Arrange
        await using var f = new LayoutFixture();
        f.Other.Group = new SectionGroup { Header = "Workspace" };
        f.Other.Icon = new Border { Width = 18, Height = 18 };
        f.Shell.NavigationLayouts.Add(new NavigationLayout { Menu = kind });
        f.Resize(770);
        var anchor = Surface(f).GetVisualDescendants().OfType<Button>().Single(b => kind == NavigationMenu.Radial
            ? b.Name == "PART_MenuLauncher"
            : b.DataContext == f.Shell.NavigationTree.Last());
        Click(anchor);
        var popup = (Flyout)FlyoutBase.GetAttachedFlyout(anchor)!;
        f.Resize(770);

        // Act
        if (kind == NavigationMenu.Radial)
        {
            Click(Row(f.Shell.NavigationTree.Last()));
            f.Resize(770);
        }

        Click(Row(f.Shell.NavigationTree.Last().Children.Single()));
        f.Resize(770);

        // Assert
        f.Shell.SelectedSection.Should().BeSameAs(f.Other);
        popup.IsOpen.Should().BeFalse();

        Button Row(NavigationNode node) => ((Control)popup.Content!).GetVisualDescendants().OfType<Button>()
            .Single(b => b.DataContext == node);
    }

    [AvaloniaFact]
    public async Task TreeToAccordion_RetainsTheActiveBranchWhenSeveralAreExpanded()
    {
        // Arrange
        await using var f = new LayoutFixture();
        f.Main.Group = new SectionGroup { Header = "One" };
        f.Other.Group = new SectionGroup { Header = "Two" };
        f.Shell.NavigationLayouts.Add(new NavigationLayout { Menu = NavigationMenu.Tree, Placement = Dock.Left });
        f.Shell.NavigationLayouts.Add(new NavigationLayout
        {
            MinWidth = 900, Menu = NavigationMenu.Accordion, Placement = Dock.Left
        });
        f.Resize(840);
        f.Shell.SelectItemCommand.Execute(f.Other);
        f.Resize(840);
        f.Shell.NavigationTree.Should().OnlyContain(n => n.IsExpanded);

        // Act
        f.Resize(940);

        // Assert
        f.Shell.NavigationTree.Last().IsExpanded.Should().BeTrue();
        f.Shell.NavigationTree.First().IsExpanded.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task MegaMenu_VisualGroupHeader_TracksChangesAndCanReopen()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var title = new TextBlock { Text = "Workspace" };
        var group = new SectionGroup { Header = title, Parent = new SectionGroup { Header = "Tools" } };
        f.Other.Group = group;
        f.Shell.NavigationLayouts.Add(new NavigationLayout { Menu = NavigationMenu.MegaMenu });
        f.Resize(940);
        var anchor = Surface(f).GetVisualDescendants().OfType<Button>()
            .Single(b => b.DataContext == f.Shell.NavigationTree.Last());

        // Act
        Click(anchor);
        f.Resize(940);
        var visible = title.IsAttachedToVisualTree();
        var replacement = new TextBlock { Text = "Project" };
        group.Header = replacement;
        f.Resize(940);
        var changed = replacement.IsAttachedToVisualTree();
        FlyoutBase.GetAttachedFlyout(anchor)!.Hide();
        f.Resize(940);
        Click(anchor);
        f.Resize(940);

        // Assert
        visible.Should().BeTrue();
        changed.Should().BeTrue();
        title.IsAttachedToVisualTree().Should().BeFalse();
        replacement.IsAttachedToVisualTree().Should().BeTrue();
    }

    [AvaloniaFact]
    public async Task Stepper_CustomItemTemplate_LeavesStepNumbersVisible()
    {
        // Arrange
        await using var f = new LayoutFixture();
        f.Shell.NavigationLayouts.Add(new NavigationLayout
        {
            Menu = NavigationMenu.Stepper,
            ItemTemplate = new FuncDataTemplate<ShellNavigationItem>((item, _) =>
                new TextBlock { Text = $"Go to {item!.Section.Header}" })
        });

        // Act
        f.Resize(770);
        var row = Surface(f).GetVisualDescendants().OfType<Button>()
            .Single(b => b.DataContext == f.Shell.NavigationTree.Last());

        // Assert
        row.GetVisualDescendants().OfType<TextBlock>().Select(t => t.Text)
            .Should().Contain(["2", "Go to Team"]);
    }

    [AvaloniaTheory]
    [InlineData(NavigationMenu.Tree)]
    [InlineData(NavigationMenu.Accordion)]
    public async Task BranchIndicators_TreeIndentsOnLeft_AccordionExpandsOnRight(NavigationMenu menu)
    {
        // Arrange
        await using var f = new LayoutFixture();
        f.Other.Group = new SectionGroup { Header = "People" };
        f.Shell.NavigationLayouts.Add(new NavigationLayout { Menu = menu, Placement = Dock.Left });

        // Act
        f.Resize(940);
        var header = Surface(f).GetVisualDescendants().OfType<Button>()
            .Single(b => b.DataContext == f.Shell.NavigationTree.Last());
        var symbol = header.GetVisualDescendants().OfType<Control>().Single(c => c.Name == "Chevron");

        // Assert
        symbol.IsEffectivelyVisible.Should().BeTrue();
        (symbol.TranslatePoint(default, header)!.Value.X < header.Bounds.Width / 2)
            .Should().Be(menu == NavigationMenu.Tree);
    }

    private static void Click(Button button) => button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

    private static Border Surface(LayoutFixture f) => f.Shell.GetVisualDescendants().OfType<Border>()
        .Single(x => x.Name == "PART_NavigationSurface");

    private static void AddSections(LayoutFixture f)
    {
        for (var index = 0; index < 14; index++)
        {
            f.Shell.Items.Add(new ShellSection { Id = $"page-{index}", Header = $"Section {index}" });
        }
    }
}

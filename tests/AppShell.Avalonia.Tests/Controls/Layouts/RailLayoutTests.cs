namespace AppShell.Avalonia.Tests.Controls.Layouts;

using AwesomeAssertions;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Templates;
using global::Avalonia.Layout;
using global::Avalonia.Styling;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Interactivity;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Controls.Sections;

public sealed class RailLayoutTests
{
    [AvaloniaTheory]
    [InlineData(Dock.Left, SplitViewDisplayMode.Overlay)]
    [InlineData(Dock.Right, SplitViewDisplayMode.Overlay)]
    [InlineData(Dock.Left, SplitViewDisplayMode.Inline)]
    [InlineData(Dock.Right, SplitViewDisplayMode.Inline)]
    public async Task Expand_AnimatedViewport_DoesNotReflowLabelsIntoTheCompactWidth(
        Dock side, SplitViewDisplayMode mode)
    {
        // Arrange
        await using var f = new LayoutFixture();
        f.Main.Header = "Notifications";
        f.Other.Group = new SectionGroup { Header = "Workspace" };
        f.Shell.NavigationLayouts.Add(new NavigationLayout
        {
            Placement = side, Menu = NavigationMenu.Rail, Width = 72, ExpandedWidth = 232,
            ShowExpandButton = true, Labels = NavigationLabels.Never, ExpansionMode = mode, IsFloating = true
        });
        f.Resize(980);
        f.DisableRailTransitions();
        var toggle = f.RailToggle;
        var split = toggle.GetVisualAncestors().OfType<SplitView>().First();
        var surface = (Border)split.Pane!;
        var viewport = surface.GetVisualAncestors().OfType<Panel>().First(p => p.Name == "PART_PaneRoot");
        var page = f.Main.CurrentPage!;
        var originalWidth = page.Bounds.Width;
        var compact = surface.Bounds.Width;

        // Act
        // Hold the opening animation at the first and an intermediate frame, independently of timing.
        viewport.Width = split.CompactPaneLength;
        toggle.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        f.Resize(980);
        var first = surface.Bounds;
        viewport.Width = 136;
        f.Resize(980);
        var middle = surface.Bounds;
        var anchor = surface.TranslatePoint(default, viewport)!.Value.X;
        viewport.ClearValue(Layoutable.WidthProperty);
        f.Resize(980);

        // Assert
        compact.Should().BeApproximately(72, 1);
        surface.Bounds.Width.Should().BeApproximately(232, 1);
        first.Size.Should().Be(surface.Bounds.Size);
        middle.Size.Should().Be(surface.Bounds.Size);
        (side == Dock.Left ? anchor : 136 - anchor - middle.Width).Should().BeApproximately(12, 1);
        page.Bounds.Width.Should().BeApproximately(originalWidth - (mode == SplitViewDisplayMode.Inline ? 160 : 0), 1);
        f.Main.CurrentPage.Should().BeSameAs(page);
    }

    [AvaloniaFact]
    public async Task Overlay_CloseThenReopen_KeepsSurfaceInTheAnimatedSlot()
    {
        // Arrange
        await using var f = new LayoutFixture();
        f.Shell.NavigationLayouts.Add(new NavigationLayout
        {
            Placement = Dock.Left, Menu = NavigationMenu.Rail, Width = 72, ExpandedWidth = 232,
            ShowExpandButton = true, Labels = NavigationLabels.Never, ExpansionMode = SplitViewDisplayMode.Overlay
        });
        f.Resize(390);
        f.DisableRailTransitions();
        var toggle = f.RailToggle;
        var split = toggle.GetVisualAncestors().OfType<SplitView>().First();
        var surface = (Border)split.Pane!;
        var viewport = surface.GetVisualAncestors().OfType<Panel>().First(p => p.Name == "PART_PaneRoot");
        f.Shell.IsRailExpanded = true;
        f.Resize(390);

        // Act
        viewport.Width = 150;
        f.Shell.IsRailExpanded = false;
        f.Resize(390);
        var closingWidth = surface.Bounds.Width;
        f.Shell.IsRailExpanded = true;
        f.Resize(390);
        var reopeningWidth = surface.Bounds.Width;
        viewport.ClearValue(Layoutable.WidthProperty);
        f.Resize(390);

        // Assert
        closingWidth.Should().BeApproximately(150, 1);
        reopeningWidth.Should().BeApproximately(232, 1);
        viewport.Bounds.Width.Should().BeApproximately(232, 1);
        f.Main.Bounds.Width.Should().BeApproximately(318, 1);
    }

    [AvaloniaTheory]
    [InlineData(SplitViewDisplayMode.Inline)]
    [InlineData(SplitViewDisplayMode.Overlay)]
    public async Task SystemBack_ChangedOnGroupedRail_PreservesButtonsAndUpdatesSplitView(SplitViewDisplayMode mode)
    {
        // Arrange
        await using var f = new LayoutFixture();
        f.Main.Group = new SectionGroup { Header = "Work" };
        f.Shell.HandleSystemBack = true;
        f.Shell.NavigationLayouts.Add(new NavigationLayout
        {
            Placement = Dock.Left, Menu = NavigationMenu.Rail, ShowExpandButton = true, ExpansionMode = mode
        });
        f.Resize(980);
        var split = f.RailToggle.GetVisualAncestors().OfType<SplitView>().First();
        var rows = split.GetVisualDescendants().OfType<Button>().Where(button => button.DataContext is NavigationNode)
            .ToArray();
        rows.Should().NotBeEmpty();
        var page = f.Main.CurrentPage;

        // Act
        f.Shell.HandleSystemBack = false;
        f.Resize(980);

        // Assert
        split.DisplayMode.Should().Be(SplitViewDisplayMode.CompactInline);
        split.Classes.Contains("local-overlay").Should().Be(mode == SplitViewDisplayMode.Overlay);
        split.GetVisualDescendants().OfType<Button>().Where(button => button.DataContext is NavigationNode)
            .Should().Equal(rows);
        f.Shell.HandleSystemBack = true;
        split.DisplayMode.Should().Be(mode == SplitViewDisplayMode.Overlay
            ? SplitViewDisplayMode.CompactOverlay
            : SplitViewDisplayMode.CompactInline);
        split.Classes.Should().NotContain("local-overlay");
        f.Main.CurrentPage.Should().BeSameAs(page);
    }

    [AvaloniaTheory]
    [InlineData(true, 12)]
    [InlineData(false, 0)]
    public async Task Surface_WidthAndMarginsApplyToBothStatesWithoutClipping(bool floating, int inset)
    {
        // Arrange
        await using var f = new LayoutFixture();
        f.Shell.NavigationLayouts.Add(new NavigationLayout
        {
            Placement = Dock.Left, Menu = NavigationMenu.Rail, Width = 72, ExpandedWidth = 220,
            IsFloating = floating, Labels = NavigationLabels.Never, ShowExpandButton = true
        });
        f.Resize(980);
        f.DisableRailTransitions();
        var button = f.RailToggle;
        var surface = button.GetVisualAncestors().OfType<Border>().First(b => b.Name == "PART_NavigationSurface");
        var compact = surface.Bounds.Width;
        var available = f.Main.Bounds.Width;

        // Act
        button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        f.Resize(980);

        // Assert
        compact.Should().BeApproximately(72, 1);
        available.Should().BeApproximately(980 - 72 - 2 * inset, 1);
        surface.Bounds.Width.Should().BeApproximately(220, 1);
        f.Main.Bounds.Width.Should().BeApproximately(980 - 220 - 2 * inset, 1);
    }

    [AvaloniaFact]
    public async Task ChangingModesWhileExpanded_MaintainsContentTemplateAndOneMenu()
    {
        // Arrange
        await using var f = new LayoutFixture();
        f.Shell.NavigationLayouts.Add(new NavigationLayout
        {
            Placement = Dock.Left, Menu = NavigationMenu.Rail, Width = 72, ExpandedWidth = 240,
            ShowExpandButton = true, ExpansionMode = SplitViewDisplayMode.Overlay
        });
        f.Shell.NavigationLayouts.Add(new NavigationLayout
        {
            MinWidth = 960, Placement = Dock.Left, Menu = NavigationMenu.Rail, Width = 72, ExpandedWidth = 240,
            ShowExpandButton = true
        });
        var builds = 0;
        f.Shell.ContentTemplate = new FuncDataTemplate<ShellSection>((section, _) =>
        {
            builds++;
            return new TextBlock { Text = section.Id };
        });
        f.Resize(959);
        f.Shell.IsRailExpanded = true;
        f.Resize(959);
        var canClose = f.Shell.ShellNavigation.CanGoBack;
        var content = f.Shell.GetVisualDescendants().OfType<TextBlock>().Single(b => b.Text == "mail");

        // Act
        f.Resize(960);
        var canCloseInline = f.Shell.ShellNavigation.CanGoBack;
        f.Shell.IsRailExpanded = false;
        f.Resize(960);

        // Assert
        canClose.Should().BeTrue();
        canCloseInline.Should().BeFalse();
        builds.Should().Be(1);
        content.IsAttachedToVisualTree().Should().BeTrue();
        f.Shell.GetVisualDescendants().OfType<Button>()
            .Count(b => b.Name == "PART_RailToggle" && b.IsEffectivelyVisible)
            .Should().Be(1);
    }

    [AvaloniaFact]
    public async Task Toggle_OnlyAnimatesPaneAndInlineReservation_WithoutAnimatingPageContent()
    {
        // Arrange
        await using var f = new LayoutFixture();
        f.Shell.NavigationLayouts.Add(new NavigationLayout
        {
            Menu = NavigationMenu.Rail, Placement = Dock.Left, ShowExpandButton = true,
            Width = 72, ExpandedWidth = 232
        });
        f.Resize(960);
        var split = f.Shell.GetVisualDescendants().OfType<SplitView>().Single(s => s.Name == "PART_NavigationRail");

        // Act
        f.Shell.IsRailExpanded = true;
        f.Resize(960);
        var animated = split.GetVisualDescendants().OfType<Control>()
            .Where(control => control.TemplatedParent == split &&
                              control.Transitions?.OfType<global::Avalonia.Animation.DoubleTransition>()
                                  .Any(t => t.Property == Layoutable.WidthProperty && t.Duration > TimeSpan.Zero) ==
                              true)
            .Select(control => control.Name);

        // Assert
        animated.Should().BeEquivalentTo(["Reserve", "PART_PaneRoot"]);
        f.Main.CurrentPage!.IsAttachedToVisualTree().Should().BeTrue();
    }

    [AvaloniaFact]
    public async Task ExpandableRail_ChangesToWidthResources_UseTheLatestThemeWithoutReplacingLayout()
    {
        // Arrange
        await using var f = new LayoutFixture();
        f.Shell.Resources["AppShell.RailWidth"] = 68d;
        f.Shell.Resources["AppShell.SidebarWidth"] = 205d;
        f.Shell.NavigationLayouts.Add(new NavigationLayout
        {
            Placement = Dock.Left, Menu = NavigationMenu.Rail, ShowExpandButton = true
        });
        f.Resize(960);
        f.DisableRailTransitions();
        var original = f.Main.Bounds.Width;

        // Act
        f.Shell.Resources["AppShell.RailWidth"] = 80d;
        f.Resize(960);
        var compact = f.Main.Bounds.Width;
        f.Shell.IsRailExpanded = true;
        f.Resize(960);
        var open = f.Main.Bounds.Width;
        f.Shell.Resources["AppShell.SidebarWidth"] = 230d;
        f.Resize(960);

        // Assert
        original.Should().BeApproximately(892, 1);
        compact.Should().BeApproximately(880, 1);
        open.Should().BeApproximately(755, 1);
        f.Main.Bounds.Width.Should().BeApproximately(730, 1);
    }

    [AvaloniaFact]
    public async Task Toggle_WithCustomThemeWidth_StaysInsideTheConfiguredPane()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var theme = new ControlTheme(typeof(Border));
        theme.Setters.Add(new Setter(Layoutable.WidthProperty, 160d));
        f.Shell.NavigationLayouts.Add(new NavigationLayout
        {
            Placement = Dock.Left, Menu = NavigationMenu.Rail, Width = 72, ExpandedWidth = 232,
            ShowExpandButton = true, Theme = theme, HorizontalAlignment = HorizontalAlignment.Left
        });
        f.Resize(960);
        f.DisableRailTransitions();
        var toggle = f.RailToggle;
        var surface = toggle.GetVisualAncestors().OfType<Border>().First(b => b.Name == "PART_NavigationSurface");
        var compact = surface.Bounds.Width;

        // Act
        f.Shell.IsRailExpanded = true;
        f.Resize(960);

        // Assert
        compact.Should().BeApproximately(72, 1);
        surface.Bounds.Width.Should().BeApproximately(232, 1);
        f.Main.Bounds.Width.Should().BeApproximately(728, 1);
    }

    [AvaloniaFact]
    public async Task StaticRail_WithoutExplicitWidth_HonorsTheCustomSurfaceTheme()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var theme = new ControlTheme(typeof(Border));
        theme.Setters.Add(new Setter(Layoutable.WidthProperty, 164d));
        f.Shell.NavigationLayouts.Add(new NavigationLayout
        {
            Placement = Dock.Left, Menu = NavigationMenu.Rail, Theme = theme
        });

        // Act
        f.Resize(960);

        // Assert
        f.Main.Bounds.Width.Should().BeApproximately(796, 1);
    }

    [AvaloniaFact]
    public async Task StaticRail_ChangesToWidthResource_AreAppliedWhileVisible()
    {
        // Arrange
        await using var f = new LayoutFixture();
        f.Shell.Resources["AppShell.RailWidth"] = 68d;
        f.Shell.NavigationLayouts.Add(new NavigationLayout { Placement = Dock.Left, Menu = NavigationMenu.Rail });
        f.Resize(960);
        var original = f.Main.Bounds.Width;

        // Act
        f.Shell.Resources["AppShell.RailWidth"] = 90d;
        f.Resize(960);

        // Assert
        original.Should().BeApproximately(892, 1);
        f.Main.Bounds.Width.Should().BeApproximately(870, 1);
    }

    [AvaloniaTheory]
    [InlineData(SplitViewDisplayMode.Inline, true)]
    [InlineData(SplitViewDisplayMode.Overlay, false)]
    public async Task ShowAfterHiddenPage_OnlyRestoresPersistentRail(SplitViewDisplayMode mode, bool expected)
    {
        // Arrange
        await using var f = new LayoutFixture();
        f.Shell.NavigationLayouts.Add(new NavigationLayout
        {
            Menu = NavigationMenu.Rail, Placement = Dock.Left, ShowExpandButton = true, ExpansionMode = mode
        });
        f.Resize(960);
        f.Shell.IsRailExpanded = true;
        f.Resize(960);
        var page = f.Main.CurrentPage!;
        AppShell.SetIsNavigationVisible(page, false);
        f.Resize(960);

        // Act
        AppShell.SetIsNavigationVisible(page, true);
        f.Resize(960);

        // Assert
        f.Shell.IsRailExpanded.Should().Be(expected);
        f.RailToggle.GetVisualAncestors().OfType<SplitView>().First().IsPaneOpen.Should().Be(expected);
        f.Shell.ShellNavigation.CanGoBack.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task HiddenNavigation_DoesNotReserveSpaceOrConsumeBack()
    {
        // Arrange
        await using var f = new LayoutFixture();
        f.Shell.NavigationLayouts.Add(new NavigationLayout
        {
            Menu = NavigationMenu.Rail, Placement = Dock.Right,
            ExpansionMode = SplitViewDisplayMode.Overlay, ShowExpandButton = true
        });
        f.Resize(1000);
        f.Shell.IsRailExpanded = true;
        f.Resize(1000);
        var page = f.Main.CurrentPage!;

        // Act
        AppShell.SetIsNavigationVisible(page, false);
        f.Resize(1000);

        // Assert
        f.Main.Bounds.Width.Should().BeApproximately(1000, 1);
        f.Shell.ShellNavigation.CanGoBack.Should().BeFalse();
        f.Shell.GetVisualDescendants().OfType<Button>().Should()
            .NotContain(b => b.Name == "PART_RailToggle" && b.IsEffectivelyVisible);
    }
}

namespace AppShell.Avalonia.Tests.Controls.Layouts;

using AwesomeAssertions;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Headless;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Input;
using global::Avalonia.Interactivity;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Controls.Sections;

public sealed class RailExpansionTests
{
    [AvaloniaTheory]
    [InlineData(Dock.Left, SplitViewDisplayMode.Inline, 720)]
    [InlineData(Dock.Right, SplitViewDisplayMode.Inline, 720)]
    [InlineData(Dock.Left, SplitViewDisplayMode.Overlay, 888)]
    [InlineData(Dock.Right, SplitViewDisplayMode.Overlay, 888)]
    public async Task Toggle_ChangesLabelsAndReservesSpaceOnlyForInline(Dock side, SplitViewDisplayMode mode,
        double expandedContentWidth)
    {
        // Arrange
        await using var f = new LayoutFixture();
        f.Shell.NavigationLayouts.Add(new NavigationLayout
        {
            Placement = side, Menu = NavigationMenu.Rail, Width = 72, Labels = NavigationLabels.Never,
            ShowExpandButton = true, ExpandedWidth = 240, ExpansionMode = mode
        });
        f.Resize(960);
        f.DisableRailTransitions();
        var button = f.RailToggle;
        var split = button.GetVisualAncestors().OfType<SplitView>().First();
        var tab = f.Shell.ContainerFromIndex(0)!;

        TextBlock? VisibleLabel() => tab.GetVisualDescendants().OfType<TextBlock>()
            .SingleOrDefault(t => t.Text == "Mail" && t.IsEffectivelyVisible);

        var compact = f.Main.Bounds.Width;
        var wasHidden = VisibleLabel() is null;

        // Act
        var position = button.TranslatePoint(new Rect(button.Bounds.Size).Center, f.Window)!.Value;
        f.Window.MouseDown(position, MouseButton.Left);
        f.Window.MouseUp(position, MouseButton.Left);
        f.Resize(960);

        // Assert
        wasHidden.Should().BeTrue();
        compact.Should().BeApproximately(888, 1);
        split.DisplayMode.Should().Be(mode == SplitViewDisplayMode.Overlay
            ? SplitViewDisplayMode.CompactOverlay
            : SplitViewDisplayMode.CompactInline);
        split.IsPaneOpen.Should().BeTrue();
        f.Shell.IsRailExpanded.Should().BeTrue();
        f.Shell.NavigationMenu.Should().Be(NavigationMenu.Rail);
        f.Main.Bounds.Width.Should().BeApproximately(expandedContentWidth, 1);
        var title = VisibleLabel();
        title.Should().NotBeNull();
        title.TranslatePoint(default, f.Window)!.Value.X.Should()
            .BeGreaterThan(tab.TranslatePoint(default, f.Window)!.Value.X + 12);
        // A second click at the same screen position has to collapse the panel on either side.
        f.Window.MouseDown(position, MouseButton.Left);
        f.Window.MouseUp(position, MouseButton.Left);
        f.Resize(960);
        f.Shell.IsRailExpanded.Should().BeFalse();
        VisibleLabel().Should().BeNull();
        f.Main.Bounds.Width.Should().BeApproximately(888, 1);
    }

    [AvaloniaTheory]
    [InlineData(SplitViewDisplayMode.Inline)]
    [InlineData(SplitViewDisplayMode.Overlay)]
    public async Task RepeatedToggle_WithGroups_PreservesPageInstancesAndNeverDetachesTheEditor(
        SplitViewDisplayMode mode)
    {
        // Arrange
        await using var f = new LayoutFixture();
        f.Main.Group = new SectionGroup { Header = "Workspace", Icon = new Border() };
        f.Main.Icon = new Border { Width = 20, Height = 20 };
        f.Shell.NavigationLayouts.Add(new NavigationLayout
        {
            Menu = NavigationMenu.Rail, Placement = Dock.Left, ShowExpandButton = true,
            Width = 72, ExpandedWidth = 248, ExpansionMode = mode, Labels = NavigationLabels.Never
        });
        f.Resize(960);
        var root = f.Main.CurrentPage!;
        var editor = new ContentPage { Content = new TextBox { Text = "draft" } };
        await f.Main.PushAsync(editor, null).WaitAsync(TimeSpan.FromSeconds(2));
        f.Resize(960);
        var tree = f.Shell.NavigationTree;
        var button = f.RailToggle;
        var detached = 0;
        editor.DetachedFromVisualTree += (_, _) => detached++;

        // Act
        for (var i = 0; i < 10; i++)
        {
            button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            f.Resize(960);
            f.Shell.GetVisualDescendants().OfType<TreeView>().Any().Should().Be(i % 2 == 0);
        }

        // Assert
        detached.Should().Be(0);
        f.Shell.SelectedSection.Should().BeSameAs(f.Main);
        f.Shell.NavigationTree.Should().BeSameAs(tree);
        f.Main.NavigationStack.Should().HaveCount(2);
        f.Main.NavigationStack[0].Should().BeSameAs(root);
        f.Main.CurrentPage.Should().BeSameAs(editor);
        editor.IsAttachedToVisualTree().Should().BeTrue();
        ((TextBox)editor.Content!).Text.Should().Be("draft");
        f.RailToggle.Should().BeSameAs(button);
    }

    [AvaloniaFact]
    public async Task Expand_ProgrammableWithoutButton_PreservesStateAcrossWidthChanges()
    {
        // Arrange
        await using var f = new LayoutFixture();
        f.Shell.NavigationLayouts.Add(new NavigationLayout { Menu = NavigationMenu.Bar });
        f.Shell.NavigationLayouts.Add(new NavigationLayout
        {
            MinWidth = 680, Menu = NavigationMenu.Rail, Placement = Dock.Right,
            Width = 72, ExpandedWidth = 240, Labels = NavigationLabels.Never
        });
        f.Shell.IsRailExpanded = true;
        f.Resize(680);
        var page = f.Main.CurrentPage!;
        var detached = 0;
        page.DetachedFromVisualTree += (_, _) => detached++;
        var expanded = f.Main.Bounds.Width;

        // Act
        f.Resize(679);
        var barWidth = f.Main.Bounds.Width;
        f.Resize(680);

        // Assert
        f.Shell.GetVisualDescendants().OfType<Button>().Should()
            .NotContain(b => b.Name == "PART_RailToggle" && b.IsEffectivelyVisible);
        expanded.Should().BeApproximately(440, 1);
        barWidth.Should().BeApproximately(679, 1);
        f.Main.Bounds.Width.Should().BeApproximately(440, 1);
        f.Shell.IsRailExpanded.Should().BeTrue();
        detached.Should().Be(0);
        f.Main.CurrentPage.Should().BeSameAs(page);
    }
}

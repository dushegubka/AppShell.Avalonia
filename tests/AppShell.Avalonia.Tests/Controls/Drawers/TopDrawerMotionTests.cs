namespace AppShell.Avalonia.Tests.Controls.Drawers;

using AwesomeAssertions;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Layout;
using global::Avalonia.Data;
using global::Avalonia.Media;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Tests.Controls.Layouts;

public sealed class TopDrawerMotionTests
{
    [AvaloniaTheory]
    [InlineData(84)]
    [InlineData(172)]
    public async Task Opening_FullHeightSurfaceStartsAboveTheContent(int height)
    {
        // Arrange
        await using var f = new LayoutFixture();
        var body = new Border();
        var drawer = new DrawerPage
        {
            Drawer = body, DrawerLength = height, DrawerPlacement = DrawerPlacement.Top,
            DrawerBehavior = DrawerBehavior.Flyout
        };
        f.Shell.Drawers.Add(drawer);
        f.Resize(780);
        var page = f.Main.Bounds;

        // Act
        drawer.IsOpen = true;
        f.Window.UpdateLayout();
        var pane = body.GetVisualAncestors().OfType<Panel>().Single(control => control.TemplatedParent is SplitView &&
                                                                               control.Name == "PART_PaneRoot");

        var firstOffset = body.TranslatePoint(default, drawer)!.Value.Y;
        drawer.IsOpen = false;
        f.Resize(780);
        drawer.IsOpen = true;
        f.Window.UpdateLayout();
        var reopenedOffset = body.TranslatePoint(default, drawer)!.Value.Y;

        // Assert
        pane.IsAnimating(Layoutable.HeightProperty).Should().BeFalse();
        pane.Bounds.Height.Should().Be(height);
        body.Bounds.Height.Should().Be(height);
        firstOffset.Should().BeApproximately(-height, 1);
        reopenedOffset.Should().BeApproximately(-height, 1);
        f.Main.Bounds.Should().Be(page);
    }

    [AvaloniaFact]
    public async Task ZeroDuration_OpensAtTheFinalPositionWithoutAFrameDelay()
    {
        // Arrange
        await using var f = new LayoutFixture();
        f.Shell.Resources["AppShell.TopDrawerSlideDuration"] = TimeSpan.Zero;
        var body = new Border();
        var drawer = new DrawerPage { Drawer = body, DrawerLength = 96, DrawerPlacement = DrawerPlacement.Top };
        f.Shell.Drawers.Add(drawer);
        f.Resize(840);

        // Act
        drawer.IsOpen = true;
        f.Window.UpdateLayout();

        // Assert
        body.TranslatePoint(default, drawer)!.Value.Y.Should().Be(0);
        body.Bounds.Height.Should().Be(96);
    }

    [AvaloniaFact]
    public async Task Reopen_WithApplicationTransform_LeavesTheCustomizationIntact()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var body = new Border();
        var drawer = new DrawerPage { Drawer = body, DrawerLength = 100, DrawerPlacement = DrawerPlacement.Top };
        f.Shell.Drawers.Add(drawer);
        f.Resize(840);
        drawer.IsOpen = true;
        f.Resize(840);
        var pane = body.GetVisualAncestors().OfType<Panel>().Single(control => control.TemplatedParent is SplitView &&
                                                                               control.Name == "PART_PaneRoot");
        drawer.IsOpen = false;
        var custom = new TranslateTransform(0, 7);
        pane.RenderTransform = custom;

        // Act
        drawer.IsOpen = true;
        f.Resize(840);
        var opened = pane.RenderTransform;
        drawer.IsOpen = false;

        // Assert
        opened.Should().BeSameAs(custom);
        pane.RenderTransform.Should().BeSameAs(custom);
    }

    [AvaloniaTheory]
    [InlineData(DrawerLayoutBehavior.CompactInline)]
    [InlineData(DrawerLayoutBehavior.CompactOverlay)]
    public async Task CompactDrawer_Open_KeepsTheAlreadyVisibleContentAtTheTop(DrawerLayoutBehavior mode)
    {
        // Arrange
        await using var f = new LayoutFixture();
        var body = new Border();
        var drawer = new DrawerPage
        {
            Drawer = body, DrawerLength = 140, CompactDrawerLength = 40,
            DrawerPlacement = DrawerPlacement.Top, DrawerLayoutBehavior = mode
        };
        f.Shell.Drawers.Add(drawer);
        f.Resize(840);

        // Act
        drawer.IsOpen = true;
        f.Window.UpdateLayout();

        // Assert
        var start = body.TranslatePoint(default, drawer)!.Value.Y;
        start.Should().BeApproximately(0, 1);
        body.Bounds.Height.Should().Be(140);
    }

    [AvaloniaFact]
    public async Task ApplicationStyle_WhenTheDrawerIsOpen_TakesPrecedenceOverTheEntrance()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var body = new Border();
        var drawer = new DrawerPage { Drawer = body, DrawerLength = 100, DrawerPlacement = DrawerPlacement.Top };
        f.Shell.Drawers.Add(drawer);
        f.Resize(840);
        drawer.IsOpen = true;
        f.Resize(840);
        var pane = body.GetVisualAncestors().OfType<Panel>().Single(control => control.TemplatedParent is SplitView &&
                                                                               control.Name == "PART_PaneRoot");
        var custom = new TranslateTransform(0, 7);

        // Act
        using var style = pane.SetValue(Visual.RenderTransformProperty, custom, BindingPriority.Style);

        // Assert
        pane.RenderTransform.Should().BeSameAs(custom);
    }

    [AvaloniaFact]
    public async Task Reopen_NullStyleBinding_ReceivesLaterApplicationTransform()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var body = new Border();
        var drawer = new DrawerPage { Drawer = body, DrawerLength = 100, DrawerPlacement = DrawerPlacement.Top };
        f.Shell.Drawers.Add(drawer);
        f.Resize(840);
        drawer.IsOpen = true;
        f.Resize(840);
        var pane = body.GetVisualAncestors().OfType<Panel>().Single(control => control.TemplatedParent is SplitView &&
                                                                               control.Name == "PART_PaneRoot");
        drawer.IsOpen = false;
        var source = new Border();
        using var binding = pane.Bind(Visual.RenderTransformProperty,
            source.GetObservable(Visual.RenderTransformProperty),
            BindingPriority.Style);
        var custom = new TranslateTransform(0, 7);

        // Act
        drawer.IsOpen = true;
        f.Resize(840);
        source.RenderTransform = custom;

        // Assert
        pane.RenderTransform.Should().BeSameAs(custom);
    }

    [AvaloniaFact]
    public async Task ChangingDuration_WhenAlreadyOpen_DoesNotStartAnotherSlide()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var body = new Border();
        var drawer = new DrawerPage { Drawer = body, DrawerLength = 110, DrawerPlacement = DrawerPlacement.Top };
        f.Shell.Drawers.Add(drawer);
        f.Resize(840);
        drawer.IsOpen = true;
        f.Resize(840);
        var pane = body.GetVisualAncestors().OfType<Panel>().Single(control => control.TemplatedParent is SplitView &&
                                                                               control.Name == "PART_PaneRoot");
        var transform = pane.RenderTransform;

        // Act
        f.Shell.Resources["AppShell.TopDrawerSlideDuration"] = TimeSpan.FromMilliseconds(440);
        f.Resize(840);

        // Assert
        transform.Should().NotBeNull();
        pane.RenderTransform.Should().BeSameAs(transform);
    }
}

namespace AppShell.Avalonia.Tests.Controls.Drawers;

using AwesomeAssertions;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Templates;
using global::Avalonia.Headless;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Markup.Xaml.Styling;
using global::Avalonia.Media;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Tests.Controls.Layouts;

public sealed class DrawerSlideTests
{
    [AvaloniaTheory]
    [InlineData(DrawerPlacement.Top, 0, -100)]
    [InlineData(DrawerPlacement.Bottom, 0, 100)]
    [InlineData(DrawerPlacement.Left, -100, 0)]
    [InlineData(DrawerPlacement.Right, 100, 0)]
    public async Task Enter_UsesTheMeasuredExtentAndDrawerEdge(DrawerPlacement edge, int x, int y)
    {
        // Arrange
        await using var f = new LayoutFixture();
        var body = new Border();
        var drawer = new DrawerPage { Drawer = body, DrawerLength = 100, DrawerPlacement = edge };
        Drawer.SetTransition(drawer, new DrawerSlide { Duration = TimeSpan.FromMinutes(1) });
        f.Shell.Drawers.Add(drawer);
        f.Resize(820);

        // Act
        drawer.IsOpen = true;
        f.Resize(820);

        // Assert
        var position = body.TranslatePoint(default, drawer)!.Value;
        var origin = new Point(edge == DrawerPlacement.Right ? drawer.Bounds.Width - 100 : 0,
            edge == DrawerPlacement.Bottom ? drawer.Bounds.Height - 100 : 0);
        (position.X - origin.X).Should().BeApproximately(x, 1);
        (position.Y - origin.Y).Should().BeApproximately(y, 1);
    }

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Reversal_HalfOpen_ContinuesFromVisiblePositionWithoutJumping(bool keyFrames)
    {
        // Arrange
        await using var f = new LayoutFixture();
        var uri = new Uri("avares://AppShell.Avalonia.Tests/Controls/Drawers/Workspace.axaml");
        var template = (IDataTemplate)new ResourceInclude(uri) { Source = uri }.Loaded["Animated"]!;
        var drawer = (DrawerPage)template.Build(null)!;
        var body = (Control)drawer.Drawer!;
        var pending = new PendingDrawerTransition();
        var selected = Drawer.GetTransition(drawer);
        Drawer.SetTransition(drawer, pending);
        f.Shell.Drawers.Add(drawer);
        f.Resize(560);
        drawer.IsOpen = true;
        f.Resize(560);
        // Freeze an in-progress frame without relying on the machine's animation clock.
        var surface = pending.Calls.Single().To!;
        surface.RenderTransform = new TranslateTransform(0, -46);
        surface.Opacity = 0.6;
        Drawer.SetTransition(drawer, keyFrames ? selected : new DrawerSlide { Duration = TimeSpan.FromMinutes(1) });
        var before = body.TranslatePoint(default, drawer)!.Value.Y;

        // Act
        drawer.IsOpen = false;
        f.Resize(560);
        AvaloniaHeadlessPlatform.ForceRenderTimerTick(2);
        var closing = body.TranslatePoint(default, drawer)!.Value.Y;
        var closingOpacity = surface.Opacity;
        drawer.IsOpen = true;
        f.Resize(560);
        AvaloniaHeadlessPlatform.ForceRenderTimerTick(2);
        pending.Calls.Single().Completion.SetResult();

        // Assert
        selected.Should().BeOfType<KeyFrameTransition>();
        before.Should().Be(-46);
        closing.Should().BeApproximately(before, 1);
        body.TranslatePoint(default, drawer)!.Value.Y.Should().BeApproximately(closing, 1);
        if (keyFrames)
        {
            closingOpacity.Should().BeApproximately(0.6, 0.01);
            surface.Opacity.Should().BeApproximately(0.6, 0.01);
        }

        f.Resize(720);
        Drawer.GetTransition(drawer).Should().BeOfType<DrawerSlide>();
    }

    [AvaloniaFact]
    public async Task DefaultTop_ReversesBeforeTheFirstFrameWithoutDroppingThePanel()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var body = new Border();
        var drawer = new DrawerPage { Drawer = body, DrawerLength = 100, DrawerPlacement = DrawerPlacement.Top };
        f.Shell.Drawers.Add(drawer);
        f.Resize(820);
        drawer.IsOpen = true;
        f.Resize(820);
        var pane = body.GetVisualAncestors().OfType<Panel>().Single(control =>
            control.TemplatedParent is SplitView && control.Name == "PART_PaneRoot");
        // A controlled frame between the two endpoints.
        var position = (TranslateTransform)pane.RenderTransform!;
        position.SetValue(TranslateTransform.YProperty, -46d, global::Avalonia.Data.BindingPriority.Animation);

        // Act
        drawer.IsOpen = false;
        f.Resize(820);
        var closing = body.TranslatePoint(default, drawer)!.Value.Y;
        var visible = body.IsEffectivelyVisible;
        drawer.IsOpen = true;
        f.Resize(820);

        // Assert
        visible.Should().BeTrue();
        closing.Should().BeApproximately(-46, 1);
        body.TranslatePoint(default, drawer)!.Value.Y.Should().BeApproximately(-46, 1);
    }

    [AvaloniaFact]
    public async Task Reversal_WhenApplicationTakesTheTransform_LeavesItsPositionUnchanged()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var body = new Border();
        var drawer = new DrawerPage { Drawer = body, DrawerLength = 100, DrawerPlacement = DrawerPlacement.Top };
        f.Shell.Drawers.Add(drawer);
        f.Resize(820);
        drawer.IsOpen = true;
        f.Resize(820);
        var pane = body.GetVisualAncestors().OfType<Panel>().Single(control =>
            control.TemplatedParent is SplitView && control.Name == "PART_PaneRoot");
        var custom = new TranslateTransform(0, 7);
        pane.RenderTransform = custom;

        // Act
        drawer.IsOpen = false;
        f.Resize(820);
        AvaloniaHeadlessPlatform.ForceRenderTimerTick(3);

        // Assert
        pane.RenderTransform.Should().BeSameAs(custom);
        custom.IsAnimating(TranslateTransform.YProperty).Should().BeFalse();
        custom.Y.Should().Be(7);
    }

    [AvaloniaFact]
    public async Task ZeroDuration_ClosesImmediatelyAndLeavesThePageInteractive()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var body = new Border();
        var drawer = new DrawerPage { Drawer = body, DrawerLength = 124, DrawerPlacement = DrawerPlacement.Top };
        Drawer.SetTransition(drawer, new DrawerSlide { Duration = TimeSpan.Zero });
        f.Shell.Drawers.Add(drawer);
        f.Resize(820);

        // Act
        drawer.IsOpen = true;
        f.Resize(820);
        var offset = body.TranslatePoint(default, drawer)!.Value.Y;
        drawer.IsOpen = false;
        f.Resize(820);

        // Assert
        offset.Should().Be(0);
        body.IsEffectivelyVisible.Should().BeFalse();
    }
}

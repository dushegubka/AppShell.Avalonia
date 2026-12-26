namespace AppShell.Avalonia.Tests.Controls.Workspace;

using AwesomeAssertions;
using global::AppShell.Avalonia.Tests.Platform;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Templates;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Tests.Controls.Layouts;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Headless;
using global::Avalonia.Input;
using global::Avalonia.Layout;

public sealed class DrawerResizeTests
{
    [AvaloniaFact]
    public async Task Resizable_OversizedBoundLength_ShrinksOnTheFirstKeyPress()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var panel = new DrawerPage { Drawer = "inspector", DrawerPlacement = DrawerPlacement.Right, IsOpen = true };
        var source = new Border { Width = 900 };
        using var binding = panel.Bind(DrawerPage.DrawerLengthProperty, source.GetObservable(Layoutable.WidthProperty));
        Drawer.GetLayouts(panel).Add(new DrawerLayout { IsResizable = true });
        f.Shell.Drawers.Add(panel);
        f.Resize(340);
        var handle = Handle(panel);

        // Act
        handle.Focus(NavigationMethod.Tab).Should().BeTrue();
        f.Window.KeyPress(Key.Right, RawInputModifiers.None, PhysicalKey.None, null);

        // Assert
        panel.DrawerLength.Should().BeLessThan(panel.Bounds.Width);
    }

    [AvaloniaTheory]
    [InlineData(DrawerPlacement.Left, Key.Right)]
    [InlineData(DrawerPlacement.Right, Key.Left)]
    [InlineData(DrawerPlacement.Top, Key.Down)]
    [InlineData(DrawerPlacement.Bottom, Key.Up)]
    public async Task Resizable_KeyboardResizesFromTheInnerEdgeAndRemembersEachRange(DrawerPlacement edge, Key increase)
    {
        // Arrange
        await using var f = new LayoutFixture();
        var panel = new DrawerPage { Drawer = "tools", IsOpen = true };
        var rules = Drawer.GetLayouts(panel);
        rules.Add(new DrawerLayout { Placement = DrawerPlacement.Bottom, Length = 140 });
        rules.Add(new DrawerLayout { MinWidth = 680, Placement = edge, Length = 220, IsResizable = true });
        f.Shell.Drawers.Add(panel);
        f.Resize(940);
        var handle = Handle(panel);

        // Act
        handle.Focus(NavigationMethod.Tab).Should().BeTrue();
        f.Window.KeyPress(increase, RawInputModifiers.None, PhysicalKey.None, null);
        var resized = panel.DrawerLength;
        f.Resize(500);
        var narrow = panel.DrawerLength;
        var hidden = !handle.IsEffectivelyVisible;
        f.Resize(1000);

        // Assert
        resized.Should().BeGreaterThan(220);
        narrow.Should().Be(140);
        hidden.Should().BeTrue();
        panel.DrawerLength.Should().Be(resized);
        panel.IsOpen.Should().BeTrue();
    }

    [AvaloniaTheory]
    [InlineData(DrawerPlacement.Right)]
    [InlineData(DrawerPlacement.Bottom)]
    public async Task Resizable_SmallerViewport_KeepsInnerHandleReachableAndRestoresLength(DrawerPlacement placement)
    {
        // Arrange
        await using var f = new LayoutFixture();
        var panel = new DrawerPage { Drawer = "inspector", IsOpen = true };
        Drawer.GetLayouts(panel).Add(new DrawerLayout { Placement = placement, IsResizable = true, Length = 520 });
        f.Shell.Drawers.Add(panel);
        f.Resize(910);

        // Act
        f.Shell.Height = 390;
        f.Resize(340);
        var length = panel.DrawerLength;
        var available = placement == DrawerPlacement.Right ? panel.Bounds.Width : panel.Bounds.Height;
        f.Shell.Height = double.NaN;
        f.Resize(910);

        // Assert
        length.Should().BeLessThanOrEqualTo(available);
        panel.DrawerLength.Should().Be(520);
        panel.IsOpen.Should().BeTrue();
    }

    [AvaloniaTheory]
    [InlineData(DrawerPlacement.Left)]
    [InlineData(DrawerPlacement.Right)]
    public async Task Auto_SideGripFollowsMouseHoverAndKeyboardFocus(DrawerPlacement edge)
    {
        // Arrange
        await using var f = new LayoutFixture();
        var input = new TextBox();
        var panel = new DrawerPage { Drawer = input, IsOpen = true };
        Drawer.GetLayouts(panel).Add(new DrawerLayout { Placement = edge, Length = 220, IsResizable = true });
        f.Shell.Drawers.Add(panel);
        f.Resize(940);
        var handle = Handle(panel);
        var point = handle.TranslatePoint(new Point(handle.Bounds.Width / 2, 60), f.Window)!.Value;
        var idle = handle.Opacity;

        // Act
        f.Window.MouseMove(point);
        var hover = handle.Opacity;
        f.Window.MouseMove(default);
        var afterLeave = handle.Opacity;
        handle.Focus(NavigationMethod.Tab).Should().BeTrue();
        var focused = handle.Opacity;
        input.Focus(NavigationMethod.Tab).Should().BeTrue();

        // Assert
        idle.Should().Be(0);
        hover.Should().Be(1);
        afterLeave.Should().Be(idle);
        focused.Should().Be(1);
        handle.Opacity.Should().Be(idle);
    }

    [AvaloniaTheory]
    [InlineData(DrawerPlacement.Left, 46, 0)]
    [InlineData(DrawerPlacement.Right, -46, 0)]
    [InlineData(DrawerPlacement.Top, 0, 46)]
    [InlineData(DrawerPlacement.Bottom, 0, -46)]
    public async Task Resize_TouchNearEdge_GrabsOnlyThePaddedGrip(DrawerPlacement edge, int dx, int dy)
    {
        // Arrange
        await using var f = new LayoutFixture();
        f.Shell.Resources["AppShell.TopDrawerSlideDuration"] = TimeSpan.Zero;
        var panel = new DrawerPage { Drawer = new TextBox(), IsOpen = true };
        Drawer.GetLayouts(panel).Add(new DrawerLayout { Placement = edge, Length = 220, IsResizable = true });
        f.Shell.Drawers.Add(panel);
        f.Resize(940);
        var handle = Handle(panel);
        var point = handle.TranslatePoint(new Rect(handle.Bounds.Size).Center, f.Window)!.Value;
        var size = dx == 0 ? handle.Bounds.Height : handle.Bounds.Width;
        var offset = dx == 0 ? new Vector(0, 18) : new Vector(18, 0);
        var start = point + offset;
        var end = start + new Vector(dx, dy);

        // Act
        using var finger = f.Window.TouchBegin(start);
        f.Window.TouchMove(finger, end);
        f.Window.TouchEnd(finger, end);
        f.Resize(940);

        // Assert
        size.Should().BeGreaterThanOrEqualTo(48);
        panel.DrawerLength.Should().BeApproximately(266, 1);
        panel.IsOpen.Should().BeTrue();
    }

    [AvaloniaFact]
    public async Task Resize_PenDragsThePaddedSideGrip()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var panel = new DrawerPage { Drawer = "Details", IsOpen = true };
        Drawer.GetLayouts(panel).Add(new DrawerLayout
            { Placement = DrawerPlacement.Right, Length = 220, IsResizable = true });
        f.Shell.Drawers.Add(panel);
        f.Resize(940);
        var point = Handle(panel).TranslatePoint(new Point(36, 90), f.Window)!.Value;

        // Act
        PenInput.Drag(f.Window, point, new Vector(-52, 0));
        f.Resize(940);

        // Assert
        panel.DrawerLength.Should().BeApproximately(272, 1);
        panel.IsOpen.Should().BeTrue();
    }

    [AvaloniaFact]
    public async Task SideGrip_CustomDrawerTemplate_PreservesTheCustomIndicator()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var panel = new DrawerPage
        {
            Drawer = "tools",
            IsOpen = true,
            DrawerPlacement = DrawerPlacement.Right,
            Template = new FuncControlTemplate<DrawerPage>((_, _) => new Thumb { Name = "PART_DrawerResize" })
        };
        Drawer.GetLayouts(panel).Add(new DrawerLayout { IsResizable = true });

        // Act
        f.Shell.Drawers.Add(panel);
        f.Resize(940);

        // Assert
        Handle(panel).Opacity.Should().Be(1);
    }

    [AvaloniaTheory]
    [InlineData(DrawerPlacement.Top)]
    [InlineData(DrawerPlacement.Bottom)]
    public async Task Auto_ChangingEdge_RestoresSideAndHorizontalDefaults(DrawerPlacement edge)
    {
        // Arrange
        await using var f = new LayoutFixture();
        var panel = new DrawerPage { Drawer = "tools", IsOpen = true };
        var layouts = Drawer.GetLayouts(panel);
        layouts.Add(new DrawerLayout { Placement = edge, Length = 160, IsResizable = true });
        layouts.Add(new DrawerLayout
            { Placement = DrawerPlacement.Right, Length = 220, MinWidth = 720, IsResizable = true });
        f.Shell.Drawers.Add(panel);
        f.Resize(940);

        // Act
        f.Resize(719);
        var horizontal = Handle(panel).Opacity;
        f.Resize(720);

        // Assert
        horizontal.Should().Be(1);
        Handle(panel).Opacity.Should().Be(0);
    }

    [AvaloniaFact]
    public async Task Floating_OuterMargin_AllowsPointerToReachTheWorkspace()
    {
        // Arrange
        await using var f = new LayoutFixture();
        f.Shell.Background = global::Avalonia.Media.Brushes.White;
        var panel = new DrawerPage { Drawer = "tools", DrawerLength = 200, IsOpen = true };
        Drawer.GetLayouts(panel).Add(new DrawerLayout { IsFloating = true });
        f.Shell.Drawers.Add(panel);
        f.Resize(740);

        // Act
        AvaloniaHeadlessPlatform.ForceRenderTimerTick(2);
        var position = panel.TranslatePoint(new Point(3, 180), f.Window)!.Value;
        var hit = f.Window.InputHitTest(position) as Visual;

        // Assert
        hit.Should().NotBeNull();
        hit.GetVisualAncestors().Should().NotContain(panel);
    }

    [AvaloniaFact]
    public async Task ResizeByMouse_RightDrawerTracksPointerAndLeavesBoundDefaultIntact()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var panel = new DrawerPage { Drawer = "properties", DrawerPlacement = DrawerPlacement.Right, IsOpen = true };
        var source = new Border { Width = 260 };
        using var binding = panel.Bind(DrawerPage.DrawerLengthProperty, source.GetObservable(Layoutable.WidthProperty));
        var rules = Drawer.GetLayouts(panel);
        rules.Add(new DrawerLayout { IsResizable = true, LayoutBehavior = DrawerLayoutBehavior.Split });
        f.Shell.Drawers.Add(panel);
        f.Resize(980);
        var handle = Handle(panel);
        var start = handle.TranslatePoint(new Point(handle.Bounds.Width / 2, 60), f.Window)!.Value;

        // Act
        f.Window.MouseDown(start, MouseButton.Left);
        f.Window.MouseMove(start.WithX(start.X - 30));
        f.Resize(980);
        f.Window.MouseMove(start.WithX(start.X - 60));
        f.Window.MouseUp(start.WithX(start.X - 60), MouseButton.Left);
        var dragged = panel.DrawerLength;
        rules.Clear();
        source.Width = 214;

        // Assert
        dragged.Should().BeApproximately(320, 2);
        panel.DrawerLength.Should().Be(214);
        panel.IsOpen.Should().BeTrue();
    }

    [AvaloniaFact]
    public async Task Floating_InsetsOnlyTheDrawerSurface_AndPreservesTheEditor()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var editor = new Border();
        var panel = new DrawerPage { Drawer = editor, IsOpen = true, DrawerLength = 200 };
        f.Shell.Drawers.Add(panel);
        Drawer.GetLayouts(panel).Add(new DrawerLayout { MinWidth = 640, IsFloating = true });
        f.Resize(450);
        var left = editor.TranslatePoint(default, panel)!.Value.X;

        // Act
        f.Resize(900);
        var offset = editor.TranslatePoint(default, panel)!.Value;
        f.Resize(510);

        // Assert
        left.Should().Be(0);
        offset.X.Should().BePositive();
        offset.Y.Should().BePositive();
        editor.TranslatePoint(default, panel)!.Value.X.Should().Be(0);
        panel.Drawer.Should().BeSameAs(editor);
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ResizingToTheMinimum_LeavesGripReachable(bool floating)
    {
        // Arrange
        await using var f = new LayoutFixture();
        var panel = new DrawerPage { Drawer = "Details", IsOpen = true };
        Drawer.GetLayouts(panel).Add(new DrawerLayout
        {
            Placement = DrawerPlacement.Right, Length = 220, IsResizable = true, IsFloating = floating
        });
        f.Shell.Drawers.Add(panel);
        f.Resize(940);
        var handle = Handle(panel);
        var start = handle.TranslatePoint(new Point(18, 60), f.Window)!.Value;

        // Act
        f.Window.MouseDown(start, MouseButton.Left);
        f.Window.MouseMove(start.WithX(start.X + 215));
        f.Window.MouseUp(start.WithX(start.X + 215), MouseButton.Left);
        f.Resize(940);

        // Assert
        var left = handle.TranslatePoint(default, panel)!.Value.X;
        (left + 48).Should().BeLessThanOrEqualTo(panel.Bounds.Width);
        panel.DrawerLength.Should().BeGreaterThanOrEqualTo(48);
    }

    private static Thumb Handle(DrawerPage panel) =>
        panel.GetVisualDescendants().OfType<Thumb>().Should().ContainSingle(x => x.IsEffectivelyVisible).Which;
}

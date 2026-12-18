namespace AppShell.Avalonia.Tests.Controls.Workspace;

using AwesomeAssertions;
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
    public async Task SideGrip_PointerAndKeyboard_RevealOnlyWhileInteracting(DrawerPlacement edge)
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
        afterLeave.Should().Be(0);
        focused.Should().Be(1);
        handle.Opacity.Should().Be(0);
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
    public async Task Grip_ChangingFromSideToHorizontalEdge_RestoresIdleIndicator(DrawerPlacement edge)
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

    private static Thumb Handle(DrawerPage panel) =>
        panel.GetVisualDescendants().OfType<Thumb>().Should().ContainSingle(x => x.IsEffectivelyVisible).Which;
}

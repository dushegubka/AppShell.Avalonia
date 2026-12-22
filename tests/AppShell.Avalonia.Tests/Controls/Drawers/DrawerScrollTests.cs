namespace AppShell.Avalonia.Tests.Controls.Drawers;

using AwesomeAssertions;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Headless;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Input;
using global::Avalonia.Layout;
using global::Avalonia.Media;
using global::AppShell.Avalonia.Tests.Controls.Layouts;

public sealed class DrawerScrollTests
{
    [AvaloniaTheory]
    [InlineData(DrawerPlacement.Top, 0, -80)]
    [InlineData(DrawerPlacement.Bottom, 260, 80)]
    [InlineData(DrawerPlacement.Left, 0, -80)]
    [InlineData(DrawerPlacement.Right, 260, 80)]
    public async Task DragAcrossRows_ScrollsWithoutClickingOrDismissing(DrawerPlacement side, int offset, int delta)
    {
        // Arrange
        await using var f = new LayoutFixture();
        var rows = new StackPanel();
        var clicks = 0;
        for (var index = 0; index < 24; index++)
        {
            var row = new Button { Height = 50, HorizontalAlignment = HorizontalAlignment.Stretch, Content = index };
            row.Click += (_, _) => clicks++;
            rows.Children.Add(row);
        }

        var viewer = new ScrollViewer { Content = rows, IsScrollInertiaEnabled = false };
        var drawer = OpenDrawer(f, viewer, side);
        viewer.Offset = new Vector(0, offset);
        f.Resize(840);

        // Act
        Drag(f, viewer, new Vector(0, delta));

        // Assert
        drawer.IsOpen.Should().BeTrue();
        ((offset - viewer.Offset.Y) * Math.Sign(delta)).Should().BeGreaterThan(20);
        clicks.Should().Be(0);
    }

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Pen_ContactScrollsUpToTheLimitWithoutDismissing(bool atEnd)
    {
        // Arrange
        await using var f = new LayoutFixture();
        var viewer = new ScrollViewer { Content = new Border { Height = 1200 }, IsScrollInertiaEnabled = false };
        var drawer = OpenDrawer(f, viewer);
        if (atEnd)
        {
            viewer.ScrollToEnd();
            f.Resize(840);
        }

        var initial = viewer.Offset;
        var point = viewer.TranslatePoint(new Point(120, 160), f.Window)!.Value;
        var target = f.Window.InputHitTest(point)!;
        using var pen = new Pointer(Pointer.GetNextFreeId(), PointerType.Pen, true);
        var hover = new PointerPointProperties(RawInputModifiers.None, PointerUpdateKind.Other);
        var down = new PointerPointProperties(RawInputModifiers.LeftMouseButton, PointerUpdateKind.LeftButtonPressed);
        var move = new PointerPointProperties(RawInputModifiers.LeftMouseButton, PointerUpdateKind.Other);
        var up = new PointerPointProperties(RawInputModifiers.None, PointerUpdateKind.LeftButtonReleased);
        var end = point - new Vector(0, 60);

        // Act
        target.RaiseEvent(new PointerEventArgs(InputElement.PointerMovedEvent, target, pen, f.Window,
            end, 10, hover, KeyModifiers.None));
        var afterHover = viewer.Offset;
        target.RaiseEvent(new PointerPressedEventArgs(target, pen, f.Window, point, 20, down, KeyModifiers.None));
        target.RaiseEvent(new PointerEventArgs(InputElement.PointerMovedEvent, target, pen, f.Window,
            end, 50, move, KeyModifiers.None));
        target.RaiseEvent(new PointerReleasedEventArgs(target, pen, f.Window, end, 60, up,
            KeyModifiers.None, MouseButton.Left));

        // Assert
        afterHover.Should().Be(initial);
        viewer.Offset.Y.Should().BePositive();
        (viewer.Offset == initial).Should().Be(atEnd);
        drawer.IsOpen.Should().BeTrue();
    }

    [AvaloniaFact]
    public async Task Wheel_OnEmptyRowSpace_ScrollsInsideTheDrawer()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var viewer = new ScrollViewer { Content = new Border { Height = 1200 } };
        OpenDrawer(f, viewer);
        var point = viewer.TranslatePoint(new Point(40, 100), f.Window)!.Value;

        // Act
        f.Window.MouseWheel(point, new Vector(0, -1));

        // Assert
        viewer.Offset.Y.Should().BePositive();
    }

    [AvaloniaFact]
    public async Task ScrollAtInnerLimit_ContinuesInOuterViewer()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var inner = new ScrollViewer { Content = new Border { Height = 600 }, Height = 180 };
        var body = new StackPanel { Children = { inner, new Border { Height = 600 } } };
        var outer = new ScrollViewer { Content = body, IsScrollInertiaEnabled = false };
        OpenDrawer(f, outer);
        inner.ScrollToEnd();
        f.Resize(840);

        // Act
        Drag(f, inner, new Vector(0, -80));

        // Assert
        outer.Offset.Y.Should().BePositive();
        f.Shell.Drawers.Single().IsOpen.Should().BeTrue();
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ListBoxAtStart_RespectsScrollChaining(bool chain)
    {
        // Arrange
        await using var f = new LayoutFixture();
        var list = new ListBox { Height = 180, ItemsSource = Enumerable.Range(1, 40) };
        ScrollViewer.SetIsScrollChainingEnabled(list, chain);
        var body = new StackPanel { Children = { list, new Border { Height = 600 } } };
        var outer = new ScrollViewer { Content = body, IsScrollInertiaEnabled = false };
        var drawer = OpenDrawer(f, outer);
        outer.Offset = new Vector(0, 60);
        f.Resize(840);

        // Act
        Drag(f, list, new Vector(0, 80));

        // Assert
        outer.Offset.Y.Should().Be(chain ? 0 : 60);
        drawer.IsOpen.Should().BeTrue();
    }

    [AvaloniaFact]
    public async Task SwipeOnNonScrollableSurface_StillDismissesTheDrawer()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var surface = new Border { Background = Brushes.Blue };
        var drawer = OpenDrawer(f, surface);

        // Act
        Drag(f, surface, new Vector(0, -80));

        // Assert
        drawer.IsOpen.Should().BeFalse();
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task DragInBlankSpace_ScrollsTheEnabledAxis(bool horizontal)
    {
        // Arrange
        await using var f = new LayoutFixture();
        var viewer = new ScrollViewer
        {
            Content = new Border { Width = 1400, Height = 1400 },
            HorizontalScrollBarVisibility = horizontal ? ScrollBarVisibility.Hidden : ScrollBarVisibility.Disabled,
            VerticalScrollBarVisibility = horizontal ? ScrollBarVisibility.Disabled : ScrollBarVisibility.Auto,
            IsScrollInertiaEnabled = false
        };
        f.Window.Content = viewer;
        f.Window.Width = 400;
        f.Resize(400);

        // Act
        Drag(f, viewer, horizontal ? new Vector(0, -80) : new Vector(-80, 0));
        var afterDisabledAxis = viewer.Offset;
        Drag(f, viewer, horizontal ? new Vector(-80, 0) : new Vector(0, -80));

        // Assert
        afterDisabledAxis.Should().Be(default(Vector));
        (horizontal ? viewer.Offset.X : viewer.Offset.Y).Should().BeGreaterThan(20);
        (horizontal ? viewer.Offset.Y : viewer.Offset.X).Should().Be(0);
    }

    [AvaloniaTheory]
    [InlineData(DrawerPlacement.Top, 1)]
    [InlineData(DrawerPlacement.Top, 6)]
    [InlineData(DrawerPlacement.Top, 40)]
    [InlineData(DrawerPlacement.Left, 1)]
    [InlineData(DrawerPlacement.Left, 40)]
    public async Task RepeatedFlickAtEndOfList_LeavesThePanelOpen(DrawerPlacement side, int step)
    {
        // Arrange
        await using var f = new LayoutFixture();
        var horizontal = side == DrawerPlacement.Left;
        var viewer = new ScrollViewer
        {
            Content = horizontal ? new Border { Width = 1200 } : new Border { Height = 1200 },
            HorizontalScrollBarVisibility = horizontal ? ScrollBarVisibility.Auto : ScrollBarVisibility.Disabled,
            VerticalScrollBarVisibility = horizontal ? ScrollBarVisibility.Disabled : ScrollBarVisibility.Auto
        };
        var drawer = OpenDrawer(f, viewer, side);
        viewer.Offset = viewer.ScrollBarMaximum;
        f.Resize(840);

        var end = viewer.Offset;
        (horizontal ? end.X : end.Y).Should().BePositive();
        var direction = horizontal ? new Vector(1, 0) : new Vector(0, 1);
        var point = viewer.TranslatePoint(new Point(120, 160), f.Window)!.Value;

        // Act
        for (var attempt = 0; attempt < 2; attempt++)
        {
            using var pointer = f.Window.TouchBegin(point);
            for (var distance = step; distance <= 80; distance += step)
            {
                f.Window.TouchMove(pointer, point - direction * distance);
            }

            f.Window.TouchEnd(pointer, point - direction * 80);
            f.Window.UpdateLayout();
        }

        // Assert
        drawer.IsOpen.Should().BeTrue();
        viewer.Offset.Should().Be(end);
    }

    private static DrawerPage OpenDrawer(LayoutFixture f, Control content,
        DrawerPlacement side = DrawerPlacement.Top)
    {
        var drawer = new DrawerPage
        {
            DrawerPlacement = side, DrawerLayoutBehavior = DrawerLayoutBehavior.Overlay,
            DrawerLength = 300, DrawerBreakpointLength = 0, Drawer = content, IsOpen = true
        };
        f.Shell.Resources["AppShell.TopDrawerSlideDuration"] = TimeSpan.Zero;
        f.Shell.Drawers.Add(drawer);
        f.Resize(840);
        AvaloniaHeadlessPlatform.ForceRenderTimerTick(2);
        return drawer;
    }

    private static void Drag(LayoutFixture f, Control viewer, Vector delta)
    {
        AvaloniaHeadlessPlatform.ForceRenderTimerTick(2);
        var start = viewer.TranslatePoint(new Rect(viewer.Bounds.Size).Center, f.Window)!.Value;
        using var pointer = f.Window.TouchBegin(start);
        f.Window.TouchMove(pointer, start + delta / 2);
        f.Window.TouchMove(pointer, start + delta);
        f.Window.TouchEnd(pointer, start + delta);
        f.Window.UpdateLayout();
    }
}

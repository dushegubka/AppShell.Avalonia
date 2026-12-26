namespace AppShell.Avalonia.Tests.Overlays.Sheets;

using AwesomeAssertions;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Controls.Templates;
using global::Avalonia.Headless;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Input;
using global::Avalonia.Interactivity;
using global::Avalonia.Media;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Overlays.BottomSheets;
using global::AppShell.Avalonia.Overlays.Dismissal;
using global::AppShell.Avalonia.Overlays.Hosting;
using global::AppShell.Avalonia.Overlays.Results;
using global::AppShell.Avalonia.Tests.Overlays.Sheets.Support;

public sealed class SheetDragTests
{
    private static readonly TimeSpan _timeout = TimeSpan.FromSeconds(5);

    [AvaloniaTheory]
    [InlineData(BottomSheetScrollMode.Default)]
    [InlineData(BottomSheetScrollMode.HandleOnly)]
    public async Task Body_ScrollAndOverscroll_KeepPositionAndResult(BottomSheetScrollMode mode)
    {
        // Arrange
        await using var f = new BottomSheetFixture();
        f.Host.BottomSheetScrollMode = mode;
        var body = new Border { Height = 1100, Background = Brushes.Blue };
        var task = f.Session.BottomSheets.ShowAsync<int, string>(1, _ => body, new BottomSheetDetents([0.5, 0.9]));
        await Ready(f);
        var scroll = body.GetVisualAncestors().OfType<ScrollViewer>().First();
        scroll.IsScrollInertiaEnabled = false;
        var p = scroll.TranslatePoint(new Point(120, 55), f.Window)!.Value;
        var height = f.Drawer.DrawerLength;

        // Act
        Swipe(f.Window, p, -40);
        var scrolled = scroll.Offset.Y;
        Swipe(f.Window, p, 65);
        Swipe(f.Window, p, 50);
        await f.LayoutAsync();

        // Assert
        scrolled.Should().BePositive();
        scroll.Offset.Y.Should().Be(0);
        f.Drawer.DrawerLength.Should().Be(height);
        task.IsCompleted.Should().BeFalse();
    }

    [AvaloniaTheory]
    [InlineData(BottomSheetSizing.Fixed)]
    [InlineData(BottomSheetSizing.Content)]
    public async Task SingleHeight_RequiresDeliberatePullAndRelease(BottomSheetSizing sizing)
    {
        // Arrange
        await using var f = new BottomSheetFixture();
        f.Host.ShowBottomSheetHandle = true;
        f.Host.BottomSheetSizing = sizing;
        var task = f.Session.BottomSheets.ShowAsync<int, string>(1, static _ =>
            new Border { Height = 150, Background = Brushes.Blue });
        await Ready(f);
        var initial = f.Drawer.DrawerLength;
        var point = Grip(f);

        // Act
        Swipe(f.Window, point, 63);
        await f.LayoutAsync();
        var afterShort = f.Drawer.DrawerLength;
        using var id = f.Window.TouchBegin(point);
        f.Window.TouchMove(id, point + new Vector(0, 90));
        await f.LayoutAsync();
        var moving = f.Drawer.DrawerLength;
        var early = task.IsCompleted;
        f.Window.TouchMove(id, point);
        f.Window.TouchEnd(id, point);
        await f.LayoutAsync();

        // Assert
        afterShort.Should().Be(initial);
        moving.Should().BeApproximately(initial - 90, 1);
        early.Should().BeFalse();
        task.IsCompleted.Should().BeFalse();
        f.Drawer.DrawerLength.Should().Be(initial);
        Swipe(f.Window, point, 64);
        (await task.WaitAsync(_timeout)).Should().Be(new OverlayResult<string>.Closed(OverlayDismissal.Dismissed));
    }

    [AvaloniaFact]
    public async Task Detents_HandleMovesBothWays_ThenDismissesBelowFirstPosition()
    {
        // Arrange
        await using var f = new BottomSheetFixture();
        var task = f.Session.BottomSheets.ShowAsync<int, string>(1, static _ => "filter",
            new BottomSheetDetents([0.4, 0.8]));
        await Ready(f);
        var initial = f.Drawer.DrawerLength;

        // Act
        Swipe(f.Window, Grip(f), -120);
        await f.LayoutAsync();
        var expanded = f.Drawer.DrawerLength;
        Swipe(f.Window, Grip(f), 145);
        await f.LayoutAsync();

        // Assert
        expanded.Should().BeApproximately(initial * 2, 1);
        f.Drawer.DrawerLength.Should().BeApproximately(initial, 1);
        task.IsCompleted.Should().BeFalse();
        Swipe(f.Window, Grip(f), 85);
        (await task.WaitAsync(_timeout)).Should().Be(new OverlayResult<string>.Closed(OverlayDismissal.Dismissed));
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Pen_RespectsSwipeFlagAndAsksGuardOnlyOnRelease(bool enabled)
    {
        // Arrange
        await using var f = new BottomSheetFixture();
        f.Host.ShowBottomSheetHandle = true;
        var triggers = new List<ModalDismissTrigger>();
        var body = new Border { Height = 100 };
        Modal.SetDismissOn(body, enabled ? ModalDismissal.Swipe : ModalDismissal.None);
        var task = f.Session.BottomSheets.ShowAsync<int, string>(1, context =>
        {
            context.Dismissal!.CanDismissAsync = request =>
            {
                triggers.Add(request.Trigger);
                return ValueTask.FromResult(false);
            };
            return body;
        });
        await Ready(f);
        var initial = f.Drawer.DrawerLength;
        var start = Grip(f);
        var end = start + new Vector(0, 90);
        f.Window.MouseMove(start);
        var target = f.Window.InputHitTest(start)!;
        using var pen = new Pointer(Pointer.GetNextFreeId(), PointerType.Pen, true);
        pen.Capture(target);
        var down = new PointerPointProperties(RawInputModifiers.LeftMouseButton, PointerUpdateKind.LeftButtonPressed);
        var move = new PointerPointProperties(RawInputModifiers.LeftMouseButton, PointerUpdateKind.Other);
        var up = new PointerPointProperties(RawInputModifiers.None, PointerUpdateKind.LeftButtonReleased);

        // Act
        target.RaiseEvent(new PointerPressedEventArgs(target, pen, f.Window, start, 10, down, KeyModifiers.None));
        target.RaiseEvent(new PointerEventArgs(InputElement.PointerMovedEvent, target, pen, f.Window,
            end, 50, move, KeyModifiers.None));
        await f.LayoutAsync();
        var before = triggers.Count;
        var moving = f.Drawer.DrawerLength;
        target.RaiseEvent(new PointerReleasedEventArgs(target, pen, f.Window, end, 60, up,
            KeyModifiers.None, MouseButton.Left));
        await f.LayoutAsync();

        // Assert
        moving.Should().BeApproximately(initial - 90, 1);
        before.Should().Be(0);
        triggers.Should().Equal(enabled ? [ModalDismissTrigger.Swipe] : Array.Empty<ModalDismissTrigger>());
        task.IsCompleted.Should().BeFalse();
        f.Drawer.DrawerLength.Should().Be(initial);
    }

    [AvaloniaFact]
    public async Task CaptureLost_AbortsDismissalAndAllowsAnotherDrag()
    {
        // Arrange
        await using var f = new BottomSheetFixture();
        f.Host.ShowBottomSheetHandle = true;
        var task = f.Session.BottomSheets.ShowAsync<int, string>(1, static _ => "filter");
        await Ready(f);
        var initial = f.Drawer.DrawerLength;
        var point = Grip(f);

        IPointer? contact = null;
        f.Window.AddHandler(InputElement.PointerPressedEvent, (_, e) => contact = e.Pointer, RoutingStrategies.Tunnel);

        // Act
        using var id = f.Window.TouchBegin(point);
        f.Window.TouchMove(id, point + new Vector(0, 100));
        await f.LayoutAsync();
        var moving = f.Drawer.DrawerLength;
        contact!.Capture(null);
        await f.LayoutAsync();

        // Assert
        moving.Should().BeLessThan(initial);
        task.IsCompleted.Should().BeFalse();
        f.Drawer.DrawerLength.Should().Be(initial);
        f.Window.TouchEnd(id, point);
        Swipe(f.Window, Grip(f), 85);
        (await task.WaitAsync(_timeout)).Should().Be(new OverlayResult<string>.Closed(OverlayDismissal.Dismissed));
    }

    [AvaloniaFact]
    public async Task SecondTouch_CannotMoveOrReleaseTheFirstContact()
    {
        // Arrange
        await using var f = new BottomSheetFixture();
        f.Host.ShowBottomSheetHandle = true;
        var task = f.Session.BottomSheets.ShowAsync<int, string>(1, static _ => "filter");
        await Ready(f);
        var initial = f.Drawer.DrawerLength;
        var point = Grip(f);

        // Act
        using var id = f.Window.TouchBegin(point);
        f.Window.TouchMove(id, point + new Vector(0, 18));
        await f.LayoutAsync();
        var moving = f.Drawer.DrawerLength;
        Swipe(f.Window, Grip(f) + new Vector(36, 0), 85);
        await f.LayoutAsync();
        var afterSecond = f.Drawer.DrawerLength;
        f.Window.TouchEnd(id, point + new Vector(0, 18));
        await f.LayoutAsync();

        // Assert
        afterSecond.Should().Be(moving);
        task.IsCompleted.Should().BeFalse();
        f.Drawer.DrawerLength.Should().Be(initial);
    }

    [AvaloniaFact]
    public async Task CaptureLost_LeavesTheOriginalDetentSelected()
    {
        // Arrange
        await using var f = new BottomSheetFixture();
        var task = f.Session.BottomSheets.ShowAsync<int, string>(1, static _ => "filter",
            new BottomSheetDetents([0.4, 0.8]));
        await Ready(f);
        var point = Grip(f);
        var initial = f.Drawer.DrawerLength;
        IPointer? contact = null;
        f.Window.AddHandler(InputElement.PointerPressedEvent, (_, e) => contact = e.Pointer, RoutingStrategies.Tunnel);

        // Act
        using var id = f.Window.TouchBegin(point);
        f.Window.TouchMove(id, point - new Vector(0, 130));
        await f.LayoutAsync();
        var moving = f.Drawer.DrawerLength;
        contact!.Capture(null);
        await f.LayoutAsync();
        f.Window.TouchEnd(id, point);

        // Assert
        moving.Should().BeGreaterThan(initial);
        f.Drawer.DrawerLength.Should().Be(initial);
        task.IsCompleted.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task Detents_ShortStop_LeavesRoomForTheHandleAndTheForm()
    {
        // Arrange
        await using var fixture = new BottomSheetFixture();
        var editor = new TextBox { Text = "draft" };
        var detents = new BottomSheetDetents([0.05, 0.75]);

        // Act
        var sheet = fixture.Session.BottomSheets.ShowAsync<int, string>(1, _ => editor, detents);
        await Ready(fixture);

        // Assert
        var handle = fixture.Drawer.GetVisualDescendants().OfType<Thumb>()
            .Should().ContainSingle(thumb => AppShellOverlayHost.GetIsBottomSheetResizeHandle(thumb)).Which;
        var scroll = editor.GetVisualAncestors().OfType<ScrollViewer>()
            .Single(AppShellOverlayHost.GetIsSheetScroll);
        fixture.Drawer.DrawerLength.Should().BeGreaterThanOrEqualTo(handle.Bounds.Height);
        scroll.Viewport.Height.Should().BePositive();
        sheet.IsCompleted.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task CustomTemplate_MarkedThumbWorksWithoutAnotherSurfaceMarker()
    {
        // Arrange
        await using var f = new BottomSheetFixture();
        f.Host.BottomSheetTemplate = CustomGrip();
        var task = f.Session.BottomSheets.ShowAsync<int, string>(1, static _ => "filter");
        await Ready(f);

        // Act
        Swipe(f.Window, Grip(f), 85);
        await f.LayoutAsync();

        // Assert
        task.IsCompletedSuccessfully.Should().BeTrue();
        (await task.WaitAsync(_timeout)).Should().Be(new OverlayResult<string>.Closed(OverlayDismissal.Dismissed));
    }

    [AvaloniaFact]
    public async Task TemplateChange_DuringDrag_RestoresHeightAndReleasesHandle()
    {
        // Arrange
        await using var f = new BottomSheetFixture();
        var task = f.Session.BottomSheets.ShowAsync<int, string>(1, static _ => "filter",
            new BottomSheetDetents([0.4, 0.8]));
        await Ready(f);
        var point = Grip(f);
        var initial = f.Drawer.DrawerLength;
        using var id = f.Window.TouchBegin(point);
        f.Window.TouchMove(id, point - new Vector(0, 115));
        await f.LayoutAsync();

        // Act
        f.Host.BottomSheetTemplate = CustomGrip();
        await f.LayoutAsync();
        f.Window.TouchEnd(id, point);
        await f.LayoutAsync();
        var afterChange = f.Drawer.DrawerLength;
        Swipe(f.Window, Grip(f), -120);
        await f.LayoutAsync();

        // Assert
        afterChange.Should().Be(initial);
        f.Drawer.DrawerLength.Should().BeApproximately(initial * 2, 1);
        task.IsCompleted.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task SecondaryButton_CannotDismissSheet()
    {
        // Arrange
        await using var f = new BottomSheetFixture();
        f.Host.ShowBottomSheetHandle = true;
        var task = f.Session.BottomSheets.ShowAsync<int, string>(1, static _ => "filter");
        await Ready(f);
        var point = Grip(f);
        var initial = f.Drawer.DrawerLength;

        // Act
        var end = point + new Vector(0, 90);
        f.Window.MouseDown(point, MouseButton.Right);
        f.Window.MouseMove(end);
        await f.LayoutAsync();
        var moving = f.Drawer.DrawerLength;
        f.Window.MouseUp(end, MouseButton.Right);
        await f.LayoutAsync();

        // Assert
        moving.Should().Be(initial);
        task.IsCompleted.Should().BeFalse();
    }

    private static IDataTemplate CustomGrip() => new FuncDataTemplate<object>((_, _) =>
    {
        var handle = new Thumb { Height = 48, Background = Brushes.Blue };
        AppShellOverlayHost.SetIsBottomSheetResizeHandle(handle, true);
        return new StackPanel { Children = { handle } };
    });

    private static void Swipe(Window window, Point point, int distance)
    {
        using var pointer = window.TouchBegin(point);
        var end = point + new Vector(0, distance);
        window.TouchMove(pointer, end);
        window.TouchEnd(pointer, end);
    }

    private static Point Grip(BottomSheetFixture f)
    {
        var handle = f.Drawer.GetVisualDescendants().OfType<Thumb>()
            .Single(t => AppShellOverlayHost.GetIsBottomSheetResizeHandle(t));
        handle.IsEffectivelyVisible.Should().BeTrue();
        handle.Bounds.Height.Should().BeGreaterThanOrEqualTo(48);
        return handle.TranslatePoint(new Rect(handle.Bounds.Size).Center, f.Window)!.Value;
    }

    private static async Task Ready(BottomSheetFixture f)
    {
        await f.LayoutAsync();
        var pane = f.Drawer.GetVisualDescendants().OfType<Panel>()
            .Single(p => p.Name == "PART_PaneRoot" && p.TemplatedParent is SplitView);
        pane.Transitions = null;
        await f.LayoutAsync();
        AvaloniaHeadlessPlatform.ForceRenderTimerTick(3);
    }
}

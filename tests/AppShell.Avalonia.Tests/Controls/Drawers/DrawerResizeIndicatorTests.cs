namespace AppShell.Avalonia.Tests.Controls.Drawers;

using AwesomeAssertions;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Controls.Templates;
using global::Avalonia.Headless;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Input;
using global::Avalonia.Markup.Xaml.Styling;
using global::Avalonia.Media;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Tests.Controls.Layouts;
using global::AppShell.Avalonia.Tests.Platform;

public sealed class DrawerResizeIndicatorTests
{
    [AvaloniaTheory]
    [InlineData(PointerType.Touch)]
    [InlineData(PointerType.Pen)]
    public async Task Auto_SideGripFollowsInputInItsOwnWindow(PointerType pointer)
    {
        // Arrange
        await using var f = new LayoutFixture();
        var drawer = Open(f, DrawerPlacement.Right);
        var second = new DrawerPage { Drawer = "Other", IsOpen = true };
        Drawer.GetLayouts(second).Add(new DrawerLayout { Placement = DrawerPlacement.Left, IsResizable = true });
        var window = new Window { Width = 480, Height = 360, Content = second };
        window.Show();
        try
        {
            window.UpdateLayout();
            var handle = Grip(drawer);
            var point = ((Border)drawer.Drawer!).TranslatePoint(new Point(30, 80), f.Window)!.Value;
            var initial = handle.Opacity;

            // Act
            if (pointer == PointerType.Touch)
            {
                using var id = f.Window.TouchBegin(point);
                f.Window.TouchEnd(id, point);
            }
            else
            {
                PenInput.Drag(f.Window, point, new Vector(0, 5));
            }

            f.Resize(900);
            var afterContact = handle.Opacity;
            f.Window.MouseDown(point, MouseButton.Left);
            f.Window.MouseUp(point, MouseButton.Left);
            f.Resize(900);

            // Assert
            initial.Should().Be(0);
            afterContact.Should().Be(1);
            handle.Opacity.Should().Be(0);
            Grip(second).Opacity.Should().Be(0);
            drawer.DrawerLength.Should().Be(220);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaTheory]
    [InlineData(DrawerPlacement.Left, DrawerResizeIndicator.Always, true, true)]
    [InlineData(DrawerPlacement.Right, DrawerResizeIndicator.OnInteraction, false, true)]
    [InlineData(DrawerPlacement.Top, DrawerResizeIndicator.OnInteraction, false, true)]
    [InlineData(DrawerPlacement.Bottom, DrawerResizeIndicator.Never, false, false)]
    [InlineData(DrawerPlacement.Right, DrawerResizeIndicator.Never, false, false)]
    public async Task Mode_ControlsIdleHoverAndFocusWithoutChangingHitArea(DrawerPlacement side,
        DrawerResizeIndicator mode, bool idle, bool interacting)
    {
        // Arrange
        await using var f = new LayoutFixture();
        f.Shell.Resources["AppShell.TopDrawerSlideDuration"] = TimeSpan.Zero;
        var drawer = Open(f, side);
        var handle = Grip(drawer);
        var original = handle.Bounds;
        Drawer.SetResizeIndicator(drawer, mode);
        f.Resize(900);
        var point = handle.TranslatePoint(new Rect(handle.Bounds.Size).Center, f.Window)!.Value;

        // Act
        var atRest = handle.Opacity;
        f.Window.MouseMove(point);
        var hover = handle.Opacity;
        f.Window.MouseMove(default);
        handle.Focus(NavigationMethod.Tab).Should().BeTrue();
        var focused = handle.Opacity;
        var key = side is DrawerPlacement.Top or DrawerPlacement.Bottom ? Key.Up : Key.Left;
        f.Window.KeyPress(key, RawInputModifiers.None, PhysicalKey.None, null);
        f.Resize(900);

        // Assert
        (atRest > 0).Should().Be(idle);
        (hover > 0).Should().Be(interacting);
        (focused > 0).Should().Be(interacting);
        handle.IsEffectivelyVisible.Should().BeTrue();
        handle.IsHitTestVisible.Should().BeTrue();
        handle.Bounds.Size.Should().Be(original.Size);
        drawer.DrawerLength.Should().NotBe(220);
        drawer.IsOpen.Should().BeTrue();
    }

    [AvaloniaTheory]
    [InlineData(PointerType.Touch)]
    [InlineData(PointerType.Pen)]
    public async Task Never_HidesOnlyTheIndicatorDuringDrag(PointerType pointer)
    {
        // Arrange
        await using var f = new LayoutFixture();
        var drawer = Open(f, DrawerPlacement.Right);
        Drawer.SetResizeIndicator(drawer, DrawerResizeIndicator.Never);
        var handle = Grip(drawer);
        var point = handle.TranslatePoint(new Point(34, 60), f.Window)!.Value;
        var delta = new Vector(-52, 0);
        double? whileMoving = null;
        handle.DragDelta += (_, _) => whileMoving = handle.Opacity;

        // Act
        if (pointer == PointerType.Touch)
        {
            using var id = f.Window.TouchBegin(point);
            f.Window.TouchMove(id, point + delta);
            f.Window.TouchEnd(id, point + delta);
        }
        else
        {
            PenInput.Drag(f.Window, point, delta);
        }

        f.Resize(900);

        // Assert
        whileMoving.Should().Be(0);
        handle.Opacity.Should().Be(0);
        handle.Bounds.Width.Should().BeGreaterThanOrEqualTo(48);
        drawer.DrawerLength.Should().BeApproximately(272, 1);
    }

    [AvaloniaFact]
    public async Task CompiledBinding_LayoutOverridesOnlyItsRangeAndRevealsLatestValue()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var source = new ResizePreferencesViewModel { GripMode = DrawerResizeIndicator.Always };
        var uri = new Uri("avares://AppShell.Avalonia.Tests/Controls/Drawers/Workspace.axaml");
        var template = (IDataTemplate)new ResourceInclude(uri) { Source = uri }.Loaded["ResizePreference"]!;
        var panel = (DrawerPage)template.Build(source)!;
        panel.DataContext = source;
        f.Shell.Drawers.Add(panel);
        f.Resize(719);
        var original = panel.Drawer;
        var grip = Grip(panel);
        var narrow = grip.Opacity;

        // Act
        f.Resize(720);
        var overridden = Drawer.GetResizeIndicator(panel);
        var hidden = grip.Opacity;
        source.GripMode = DrawerResizeIndicator.OnInteraction;
        f.Resize(900);
        var pinned = Drawer.GetResizeIndicator(panel);
        f.Resize(719);
        var restored = Drawer.GetResizeIndicator(panel);
        source.GripMode = DrawerResizeIndicator.Always;
        f.Resize(719);

        // Assert
        narrow.Should().Be(1);
        overridden.Should().Be(DrawerResizeIndicator.Never);
        hidden.Should().Be(0);
        pinned.Should().Be(DrawerResizeIndicator.Never);
        restored.Should().Be(DrawerResizeIndicator.OnInteraction);
        grip.Opacity.Should().Be(1);
        Grip(panel).Should().BeSameAs(grip);
        panel.Drawer.Should().BeSameAs(original);
        panel.IsOpen.Should().BeTrue();
    }

    [AvaloniaFact]
    public async Task ExplicitAuto_OverridesNeverUntilRulesAreRemoved()
    {
        // Arrange
        await using var f = new LayoutFixture();
        f.Shell.Resources["AppShell.TopDrawerSlideDuration"] = TimeSpan.Zero;
        var panel = new DrawerPage { IsOpen = true, DrawerPlacement = DrawerPlacement.Top };
        var source = new DrawerPage();
        Drawer.SetResizeIndicator(source, DrawerResizeIndicator.Never);
        using var binding = panel.Bind(Drawer.ResizeIndicatorProperty,
            source.GetObservable(Drawer.ResizeIndicatorProperty));
        var layouts = Drawer.GetLayouts(panel);
        layouts.Add(new DrawerLayout { ResizeIndicator = DrawerResizeIndicator.Auto, IsResizable = true });
        f.Shell.Drawers.Add(panel);
        f.Resize(800);

        // Act
        var effective = Drawer.GetResizeIndicator(panel);
        var opacity = Grip(panel).Opacity;
        layouts.Clear();
        var restored = Drawer.GetResizeIndicator(panel);
        Drawer.SetResizeIndicator(source, DrawerResizeIndicator.Always);

        // Assert
        effective.Should().Be(DrawerResizeIndicator.Auto);
        opacity.Should().Be(1);
        restored.Should().Be(DrawerResizeIndicator.Never);
        Drawer.GetResizeIndicator(panel).Should().Be(DrawerResizeIndicator.Always);
        Grip(panel).IsVisible.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task Auto_ChangingLayoutAndOpeningAnotherDrawer_PreservesTouchModeUntilMouseMoves()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var drawer = Open(f, DrawerPlacement.Right);
        Drawer.GetLayouts(drawer).Add(new DrawerLayout { MinWidth = 940, IsResizable = false });
        var point = ((Border)drawer.Drawer!).TranslatePoint(new Point(30, 80), f.Window)!.Value;
        using var id = f.Window.TouchBegin(point);
        f.Window.TouchEnd(id, point);
        f.Resize(900);
        var touched = Grip(drawer).Opacity;

        // Act
        f.Resize(980);
        f.Resize(900);
        var restored = Grip(drawer).Opacity;
        var another = Open(f, DrawerPlacement.Left);
        var newGrip = Grip(another).Opacity;
        f.Window.MouseMove(new Point(700, 120));
        f.Resize(900);

        // Assert
        touched.Should().Be(1);
        restored.Should().Be(1);
        newGrip.Should().Be(1);
        Grip(drawer).Opacity.Should().Be(0);
        Grip(another).Opacity.Should().Be(0);
    }

    [AvaloniaFact]
    public async Task Auto_FirstTouchOpensLazySidePanelWithIndicatorAlreadyVisible()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var open = new Button { Content = "Inspector" };
        var shell = f.Shell;
        shell.Header = open;
        open.Click += (_, _) =>
        {
            var panel = new DrawerPage { Drawer = "Details", DrawerPlacement = DrawerPlacement.Right, IsOpen = true };
            Drawer.GetLayouts(panel).Add(new DrawerLayout { IsResizable = true, Length = 220 });
            shell.Drawers.Add(panel);
        };
        f.Resize(900);
        AvaloniaHeadlessPlatform.ForceRenderTimerTick(3);
        var point = open.TranslatePoint(new Rect(open.Bounds.Size).Center, f.Window)!.Value;

        // Act
        using var id = f.Window.TouchBegin(point);
        f.Window.TouchEnd(id, point);
        f.Resize(900);

        // Assert
        var drawer = f.Shell.Drawers.Should().ContainSingle().Which;
        Drawer.GetResizeIndicator(drawer).Should().Be(DrawerResizeIndicator.Auto);
        Grip(drawer).Opacity.Should().Be(1);
    }

    [AvaloniaFact]
    public async Task Never_KeyboardFocus_HasAnIndependentFocusOutline()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var drawer = Open(f, DrawerPlacement.Right);
        Drawer.SetResizeIndicator(drawer, DrawerResizeIndicator.Never);
        var handle = Grip(drawer);

        // Act
        handle.Focus(NavigationMethod.Tab).Should().BeTrue();
        f.Resize(900);
        var layer = AdornerLayer.GetAdornerLayer(handle)!;
        var outline = layer.Children.OfType<Border>().SingleOrDefault(b => AdornerLayer.GetAdornedElement(b) == handle);

        // Assert
        handle.Opacity.Should().Be(0);
        outline.Should().NotBeNull();
        outline.IsHitTestVisible.Should().BeFalse();
        outline.BorderThickness.Left.Should().BePositive();
        outline.Bounds.Size.Should().Be(handle.Bounds.Size);
    }

    [AvaloniaFact]
    public async Task OnInteraction_ContactShowsOnlyWhileDragging()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var drawer = Open(f, DrawerPlacement.Right);
        Drawer.SetResizeIndicator(drawer, DrawerResizeIndicator.OnInteraction);
        var handle = Grip(drawer);
        var point = handle.TranslatePoint(new Point(24, 80), f.Window)!.Value;

        // Act
        var idle = handle.Opacity;
        using var id = f.Window.TouchBegin(point);
        f.Window.TouchMove(id, point - new Vector(50, 0));
        var active = handle.Opacity;
        f.Window.TouchEnd(id, point - new Vector(50, 0));
        f.Resize(900);

        // Assert
        idle.Should().Be(0);
        active.Should().Be(1);
        handle.Opacity.Should().Be(0);
        drawer.DrawerLength.Should().BeApproximately(270, 1);
    }

    private static DrawerPage Open(LayoutFixture f, DrawerPlacement side)
    {
        var drawer = new DrawerPage
        {
            Drawer = new Border { Background = Brushes.Blue },
            IsOpen = true,
            DrawerPlacement = side
        };
        Drawer.GetLayouts(drawer).Add(new DrawerLayout { IsResizable = true, Length = 220 });
        f.Shell.Drawers.Add(drawer);
        f.Resize(900);
        AvaloniaHeadlessPlatform.ForceRenderTimerTick(3);
        return drawer;
    }

    private static Thumb Grip(DrawerPage drawer) => drawer.GetVisualDescendants().OfType<Thumb>()
        .Single(t => t.Name == "PART_DrawerResize");
}

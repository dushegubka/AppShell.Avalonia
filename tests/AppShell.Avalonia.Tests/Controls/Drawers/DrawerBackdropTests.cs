namespace AppShell.Avalonia.Tests.Controls.Drawers;

using AwesomeAssertions;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Headless;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Input;
using global::Avalonia.Media;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Tests.Controls.Layouts;

public sealed class DrawerBackdropTests
{
    [AvaloniaTheory]
    [InlineData(DrawerPlacement.Top, 30, 70)]
    [InlineData(DrawerPlacement.Bottom, 30, 70)]
    [InlineData(DrawerPlacement.Left, 70, 30)]
    [InlineData(DrawerPlacement.Right, 70, 30)]
    public async Task FloatingOverlay_ShadesTheGutterAndDismissesOnTap(DrawerPlacement side, int x, int y)
    {
        // Arrange
        await using var f = new LayoutFixture();
        f.Shell.Resources["AppShell.TopDrawerSlideDuration"] = TimeSpan.Zero;
        var drawer = Flyout();
        drawer.DrawerBehavior = DrawerBehavior.Auto;
        drawer.DrawerPlacement = side;
        drawer.DrawerLayoutBehavior = DrawerLayoutBehavior.Overlay;
        drawer.DrawerBreakpointLength = 0;
        Drawer.SetBackdropScope(drawer, DrawerBackdropScope.Shell);
        Drawer.GetLayouts(drawer).Add(new DrawerLayout { IsFloating = true, MaxWidth = 380, MaxHeight = 240 });
        f.Shell.Drawers.Add(drawer);
        f.Resize(840);

        // Act
        var position = new Point(side == DrawerPlacement.Right ? drawer.Bounds.Width - x : x,
            side == DrawerPlacement.Bottom ? drawer.Bounds.Height - y : y);
        AvaloniaHeadlessPlatform.ForceRenderTimerTick(2);
        var point = drawer.TranslatePoint(position, f.Window)!.Value;
        var brush = (f.Window.InputHitTest(point) as Border)?.Background;
        f.Window.MouseDown(point, MouseButton.Left);
        f.Window.MouseUp(point, MouseButton.Left);

        // Assert
        brush.Should().BeSameAs(Brushes.Red);
        drawer.IsOpen.Should().BeFalse();
    }

    [AvaloniaTheory]
    [InlineData(20)]
    [InlineData(560)]
    public async Task Scope_OpenFlyout_CoversFrameOnlyWhenRequested(int y)
    {
        // Arrange
        await using var f = new LayoutFixture();
        var header = new Border { Height = 50, Background = Brushes.Blue };
        var footer = new Border { Height = 40, Background = Brushes.Green };
        f.Shell.Header = header;
        f.Shell.Footer = footer;
        var drawer = Flyout();
        f.Shell.Drawers.Add(drawer);
        f.Resize(840);
        var frame = y == 20 ? header : footer;
        var initial = Hit(f, 480, y);
        var originalPage = f.Main.Bounds;

        // Act
        Drawer.SetBackdropScope(drawer, DrawerBackdropScope.Shell);
        f.Resize(840);
        var shaded = (Hit(f, 480, y) as Border)?.Background;
        var content = (Hit(f, 480, 220) as Border)?.Background;
        var pane = Hit(f, 50, 220);
        Drawer.SetBackdropScope(drawer, DrawerBackdropScope.Content);
        f.Resize(840);

        // Assert
        initial.Should().BeSameAs(frame);
        shaded.Should().BeSameAs(Brushes.Red, "the frame must be covered before reverting the scope");
        content.Should().BeSameAs(Brushes.Red, "the native backdrop must remain inside the host");
        pane.Should().BeSameAs(drawer.Drawer);
        Hit(f, 480, y).Should().BeSameAs(frame);
        f.Main.Bounds.Should().Be(originalPage);
        drawer.IsOpen.Should().BeTrue();
    }

    [AvaloniaFact]
    public async Task HeaderPress_VetoThenDismiss_RespectsBindingAndNeverInvokesButtonBelow()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var button = new Button { Height = 50, Content = "Other" };
        f.Shell.Header = button;
        var clicks = 0;
        button.Click += (_, _) => clicks++;
        var drawer = Flyout();
        Drawer.SetBackdropScope(drawer, DrawerBackdropScope.Shell);
        var source = new Border();
        using var binding = drawer.Bind(DrawerPage.IsOpenProperty, source.GetObservable(Visual.IsVisibleProperty));
        var attempts = 0;
        drawer.Closing += (_, e) => e.Cancel = ++attempts == 1;
        f.Shell.Drawers.Add(drawer);
        f.Resize(840);

        // Act
        ClickHeader(f);
        var vetoed = drawer.IsOpen;
        var afterFirst = attempts;
        ClickHeader(f);
        var dismissed = !drawer.IsOpen;
        source.IsVisible = false;
        source.IsVisible = true;
        f.Resize(840);

        // Assert
        afterFirst.Should().Be(1);
        attempts.Should().Be(2);
        vetoed.Should().BeTrue("the first close is cancelled");
        dismissed.Should().BeTrue("the second close is permitted");
        clicks.Should().Be(0);
        drawer.IsOpen.Should().BeTrue();
    }

    [AvaloniaFact]
    public async Task BrushAndVisibility_UpdateTheOpenFrameWithoutLeavingAHitTarget()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var header = new Border { Height = 50, Background = Brushes.Green };
        f.Shell.Header = header;
        var drawer = Flyout();
        Drawer.SetBackdropScope(drawer, DrawerBackdropScope.Shell);
        f.Shell.Drawers.Add(drawer);
        f.Resize(840);

        // Act
        drawer.BackdropBrush = Brushes.Blue;
        f.Resize(840);
        var changed = (Hit(f, 25, 20) as Border)?.Background;
        drawer.BackdropBrush = null;
        f.Resize(840);
        var noBrush = Hit(f, 25, 20);
        drawer.BackdropBrush = Brushes.Red;
        drawer.IsVisible = false;
        f.Resize(840);
        var hidden = Hit(f, 25, 20);
        drawer.IsVisible = true;
        f.Resize(840);
        f.Shell.Drawers.Clear();
        f.Resize(840);

        // Assert
        changed.Should().BeSameAs(Brushes.Blue);
        noBrush.Should().BeSameAs(header);
        hidden.Should().BeSameAs(header);
        Hit(f, 25, 20).Should().BeSameAs(header);
    }

    private static DrawerPage Flyout() => new()
    {
        DrawerLength = 180, DrawerPlacement = DrawerPlacement.Left,
        DrawerBehavior = DrawerBehavior.Flyout, BackdropBrush = Brushes.Red,
        IsOpen = true, Drawer = new Border { Background = Brushes.Gray }
    };

    private static Visual? Hit(LayoutFixture f, int x, int y)
    {
        AvaloniaHeadlessPlatform.ForceRenderTimerTick(2);
        return f.Window.InputHitTest(f.Shell.TranslatePoint(new Point(x, y), f.Window)!.Value) as Visual;
    }

    private static void ClickHeader(LayoutFixture f)
    {
        AvaloniaHeadlessPlatform.ForceRenderTimerTick(2);
        var point = f.Shell.TranslatePoint(new Point(18, 20), f.Window)!.Value;
        f.Window.MouseDown(point, MouseButton.Left);
        f.Window.MouseUp(point, MouseButton.Left);
        f.Resize(840);
    }
}

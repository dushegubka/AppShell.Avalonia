namespace AppShell.Avalonia.Tests.Controls.Drawers;

using AwesomeAssertions;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Headless;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Input;
using global::Avalonia.Interactivity;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Tests.Controls.Layouts;

public sealed class DrawerInteractionTests
{
    private static readonly TimeSpan _timeout = TimeSpan.FromSeconds(5);

    [AvaloniaTheory]
    [InlineData(DrawerLayoutBehavior.Overlay)]
    [InlineData(DrawerLayoutBehavior.CompactOverlay)]
    public async Task Pointer_OnOtherDrawerOrPage_LeavesIndependentToolsOpen(DrawerLayoutBehavior behavior)
    {
        // Arrange
        await using var f = new LayoutFixture();
        f.Shell.Background = global::Avalonia.Media.Brushes.White;
        f.Shell.TabStripPlacement = Dock.Top;
        var left = Tools(DrawerPlacement.Left);
        var right = Tools(DrawerPlacement.Right);
        left.DrawerLayoutBehavior = behavior;
        right.DrawerLayoutBehavior = behavior;
        f.Shell.Drawers.Add(left);
        f.Shell.Drawers.Add(right);
        f.Resize(820);
        var pressed = 0;
        left.AddHandler(InputElement.PointerPressedEvent, (_, _) => pressed++, RoutingStrategies.Tunnel);
        right.AddHandler(InputElement.PointerPressedEvent, (_, _) => pressed++, RoutingStrategies.Tunnel);

        // Act
        Click(f, 80);
        Click(f, 740);
        Click(f, 400);

        // Assert
        pressed.Should().Be(2);
        left.IsOpen.Should().BeTrue();
        right.IsOpen.Should().BeTrue();
    }

    [AvaloniaFact]
    public async Task Escape_FocusInEarlierDrawer_OnlyDismissesTopmost()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var left = Tools(DrawerPlacement.Left);
        var right = Tools(DrawerPlacement.Right);
        var field = new TextBox();
        left.Drawer = field;
        f.Shell.Drawers.Add(left);
        f.Shell.Drawers.Add(right);
        f.Resize(820);
        field.Focus().Should().BeTrue();

        // Act
        f.Window.KeyPress(Key.Escape, RawInputModifiers.None, PhysicalKey.Escape, null);
        f.Resize(820);

        // Assert
        left.IsOpen.Should().BeTrue();
        right.IsOpen.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task Split_ReservesSpaceForMainPage_OverlayDoesNot()
    {
        // Arrange
        await using var f = new LayoutFixture();
        f.Shell.TabStripPlacement = Dock.Top;
        var left = Tools(DrawerPlacement.Left);
        left.DrawerLayoutBehavior = DrawerLayoutBehavior.Split;
        var right = Tools(DrawerPlacement.Right);
        f.Shell.Drawers.Add(left);
        f.Shell.Drawers.Add(right);

        // Act
        f.Resize(820);
        var within = f.Main.TranslatePoint(default, f.Shell)!.Value;
        var width = f.Main.Bounds.Width;
        left.IsOpen = false;
        f.Resize(820);

        // Assert
        within.X.Should().BeApproximately(180, 1);
        width.Should().BeApproximately(640, 1);
        f.Main.Bounds.Width.Should().BeApproximately(820, 1);
        right.IsOpen.Should().BeTrue();
    }

    [AvaloniaFact]
    public async Task HiddenOrLockedDrawer_DoesNotInterceptBack()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var pinned = Tools(DrawerPlacement.Left);
        pinned.DrawerBehavior = DrawerBehavior.Locked;
        f.Shell.Drawers.Add(pinned);
        var hidden = Tools(DrawerPlacement.Right);
        hidden.IsVisible = false;
        f.Shell.Drawers.Add(hidden);
        f.Resize(780);

        // Act
        var result = await f.Session.Navigation.GoBackAsync().WaitAsync(_timeout);

        // Assert
        result.Should().Be(NavigationResult.NoHistory);
        f.Session.Navigation.CanGoBack.Should().BeFalse();
        pinned.IsOpen.Should().BeTrue();
    }

    [AvaloniaFact]
    public async Task Back_LeavesPreviouslyOpenDrawerAfterReopeningSibling()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var left = Tools(DrawerPlacement.Left);
        var right = Tools(DrawerPlacement.Right);
        f.Shell.Drawers.Add(left);
        f.Shell.Drawers.Add(right);
        f.Resize(840);
        left.IsOpen = false;
        left.IsOpen = true;

        // Act
        var back = new RoutedEventArgs(TopLevel.BackRequestedEvent);
        f.Window.RaiseEvent(back);
        f.Resize(840);

        // Assert
        left.IsOpen.Should().BeFalse();
        right.IsOpen.Should().BeTrue();
        back.Handled.Should().BeTrue();
    }

    private static DrawerPage Tools(DrawerPlacement edge) => new()
    {
        DrawerPlacement = edge, DrawerLength = 180, IsOpen = true,
        Drawer = new Border { Background = global::Avalonia.Media.Brushes.Gray }
    };

    private static void Click(LayoutFixture f, int x)
    {
        var position = f.Shell.TranslatePoint(new Point(x, 280), f.Window)!.Value;
        f.Window.MouseDown(position, MouseButton.Left);
        f.Window.MouseUp(position, MouseButton.Left);
        f.Resize(820);
    }
}

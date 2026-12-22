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
using global::AppShell.Avalonia.Tests.Platform;

public sealed class DrawerBackdropGestureTests
{
    [AvaloniaTheory]
    [InlineData(30)]
    [InlineData(180)]
    public async Task Backdrop_MovementCancelsDismissal_ButTapCloses(int y)
    {
        // Arrange
        await using var f = new LayoutFixture();
        var drawer = Open(f);
        var p = f.Shell.TranslatePoint(new Point(465, y), f.Window)!.Value;
        var attempts = 0;
        drawer.Closing += (_, _) => attempts++;

        // Act
        using var id = f.Window.TouchBegin(p);
        var onPress = drawer.IsOpen;
        f.Window.TouchMove(id, p - new Vector(80, 0));
        f.Window.TouchEnd(id, p - new Vector(80, 0));
        f.Resize(780);

        // Assert
        onPress.Should().BeTrue();
        attempts.Should().Be(0);
        drawer.IsOpen.Should().BeTrue();
        using var tap = f.Window.TouchBegin(p);
        f.Window.TouchEnd(tap, p);
        f.Resize(780);
        attempts.Should().Be(1);
        drawer.IsOpen.Should().BeFalse();
    }

    [AvaloniaTheory]
    [InlineData(30)]
    [InlineData(180)]
    public async Task Backdrop_PenDragAndSecondaryButton_LeaveDrawerOpen(int y)
    {
        // Arrange
        await using var f = new LayoutFixture();
        var drawer = Open(f);
        var p = f.Shell.TranslatePoint(new Point(465, y), f.Window)!.Value;

        // Act
        PenInput.Drag(f.Window, p, new Vector(0, 60));
        f.Window.MouseDown(p, MouseButton.Right);
        f.Window.MouseUp(p, MouseButton.Right);
        f.Resize(780);

        // Assert
        drawer.IsOpen.Should().BeTrue();
    }

    [AvaloniaFact]
    public async Task ContactsAcrossFrameAndContent_CancelEachOther()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var drawer = Open(f);
        var header = f.Shell.TranslatePoint(new Point(465, 30), f.Window)!.Value;
        var page = f.Shell.TranslatePoint(new Point(465, 180), f.Window)!.Value;
        var attempts = 0;
        drawer.Closing += (_, _) => attempts++;

        // Act
        using var a = f.Window.TouchBegin(header);
        using var b = f.Window.TouchBegin(page);
        f.Window.TouchEnd(a, header);
        f.Window.TouchEnd(b, page);
        f.Resize(780);

        // Assert
        attempts.Should().Be(0);
        drawer.IsOpen.Should().BeTrue();
    }

    private static DrawerPage Open(LayoutFixture f)
    {
        f.Shell.Header = new Border { Height = 70, Background = Brushes.Green };
        var drawer = new DrawerPage
        {
            Drawer = "Details", IsOpen = true, DrawerLength = 195,
            DrawerBehavior = DrawerBehavior.Flyout, BackdropBrush = Brushes.Gray
        };
        Drawer.SetBackdropScope(drawer, DrawerBackdropScope.Shell);
        f.Shell.Drawers.Add(drawer);
        f.Resize(780);
        AvaloniaHeadlessPlatform.ForceRenderTimerTick(3);
        return drawer;
    }
}

namespace AppShell.Avalonia.Tests.Overlays.Toasts;

using AwesomeAssertions;
using global::AppShell.Avalonia.Tests.Platform;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Headless;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Input;
using global::Avalonia.Interactivity;
using global::AppShell.Avalonia.Overlays.Toasts;
using global::AppShell.Avalonia.Tests.Overlays.Sheets.Support;

public sealed class ToastSwipeTests
{
    [AvaloniaTheory]
    [InlineData(15, 15, false)]
    [InlineData(85, 0, false)]
    [InlineData(85, -70, false)]
    [InlineData(85, 85, true)]
    public async Task Swipe_UsesDistanceAtRelease(int move, int release, bool dismiss)
    {
        // Arrange
        await using var f = new BottomSheetFixture();
        f.Host.ToastSwipeDirection = ToastSwipeDirection.Right;
        var label = new TextBlock { Text = "Draft details", Width = 190 };
        var task = f.Session.Toasts.ShowAsync<int, string>(1, _ => label);
        await f.LayoutAsync();
        var p = label.TranslatePoint(new Point(34, 8), f.Window)!.Value;

        // Act
        using var id = f.Window.TouchBegin(p);
        f.Window.TouchMove(id, p + new Vector(move, 0));
        await f.LayoutAsync();
        var early = f.Host.Toasts.Count == 0;
        f.Window.TouchEnd(id, p + new Vector(release, 0));
        await f.LayoutAsync();

        // Assert
        early.Should().BeFalse();
        (f.Host.Toasts.Count == 0).Should().Be(dismiss);
        task.IsCompleted.Should().Be(dismiss);
    }

    [AvaloniaTheory]
    [InlineData(true, ToastSwipeDirection.Right)]
    [InlineData(true, ToastSwipeDirection.Up)]
    [InlineData(false, ToastSwipeDirection.Right)]
    public async Task Swipe_StartingInsideInteractiveContent_DoesNotDismiss(bool button, ToastSwipeDirection direction)
    {
        // Arrange
        await using var f = new BottomSheetFixture();
        f.Host.ToastSwipeDirection = direction;
        Control child = button ? new Button { Content = "Save" } : new TextBox { Text = "Draft" };
        var clicks = 0;
        if (child is Button action)
        {
            action.Click += (_, _) => clicks++;
        }

        child.Width = 210;
        var pending = f.Session.Toasts.ShowAsync<int, string>(1, _ => child);
        await f.LayoutAsync();
        var p = child.TranslatePoint(new Point(18, 12), f.Window)!.Value;

        // Act
        using var finger = f.Window.TouchBegin(p);
        for (var delta = 9; delta <= 90; delta += 9)
        {
            f.Window.TouchMove(finger, p + new Vector(delta, 0));
        }

        f.Window.TouchEnd(finger, p + new Vector(90, 0));
        await f.LayoutAsync();

        // Assert
        clicks.Should().Be(0);
        pending.IsCompleted.Should().BeFalse();
        f.Host.Toasts.Should().ContainSingle();
    }

    [AvaloniaFact]
    public async Task TapOnActionButton_StillInvokesItOnce()
    {
        // Arrange
        await using var f = new BottomSheetFixture();
        f.Host.ToastSwipeDirection = ToastSwipeDirection.Right;
        var button = new Button { Content = "Save" };
        var clicks = 0;
        button.Click += (_, _) => clicks++;
        var pending = f.Session.Toasts.ShowAsync<int, string>(1, _ => button);
        await f.LayoutAsync();
        var p = button.TranslatePoint(new Rect(button.Bounds.Size).Center, f.Window)!.Value;

        // Act
        using var id = f.Window.TouchBegin(p);
        f.Window.TouchEnd(id, p);
        await f.LayoutAsync();

        // Assert
        clicks.Should().Be(1);
        pending.IsCompleted.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task LosingCapture_DoesNotCommitSwipe()
    {
        // Arrange
        await using var f = new BottomSheetFixture();
        f.Host.ToastSwipeDirection = ToastSwipeDirection.Up;
        var label = new TextBlock { Text = "Updates", Width = 180 };
        var pending = f.Session.Toasts.ShowAsync<int, string>(1, _ => label);
        await f.LayoutAsync();
        var p = label.TranslatePoint(new Point(40, 8), f.Window)!.Value;
        IPointer? contact = null;
        f.Window.AddHandler(InputElement.PointerPressedEvent, (_, e) => contact = e.Pointer, RoutingStrategies.Tunnel);

        // Act
        using var finger = f.Window.TouchBegin(p);
        f.Window.TouchMove(finger, p - new Vector(0, 80));
        contact!.Capture(null);
        f.Window.TouchEnd(finger, p - new Vector(0, 80));
        await f.LayoutAsync();

        // Assert
        pending.IsCompleted.Should().BeFalse();
        f.Host.Toasts.Should().ContainSingle();
    }

    [AvaloniaFact]
    public async Task Pen_ChangingCaretInEditor_DoesNotDismiss()
    {
        // Arrange
        await using var f = new BottomSheetFixture();
        f.Host.ToastSwipeDirection = ToastSwipeDirection.Right;
        var editor = new TextBox { Text = "Draft text", Width = 180 };
        var task = f.Session.Toasts.ShowAsync<int, string>(1, _ => editor);
        await f.LayoutAsync();
        var p = editor.TranslatePoint(new Point(18, 12), f.Window)!.Value;

        // Act
        PenInput.Drag(f.Window, p, new Vector(85, 0));
        await f.LayoutAsync();

        // Assert
        editor.Text.Should().Be("Draft text");
        task.IsCompleted.Should().BeFalse();
    }
}

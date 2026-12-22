namespace AppShell.Avalonia.Tests.Overlays;

using AwesomeAssertions;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Presenters;
using global::Avalonia.Headless;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Tests.Overlays.SafeArea.Support;
using global::AppShell.Avalonia.Tests.Overlays.Sheets.Support;

public sealed class OverlayKeyboardTests
{
    [AvaloniaTheory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public async Task Keyboard_ProtectsToastEditorAndRestoresOriginalPosition(bool positioned, bool stack)
    {
        // Arrange
        var pane = new TestInputPane();
        var insets = new TestInsets();
        await using var f = new BottomSheetFixture(pane.Feature, insets.Feature);
        var position = new Point(15, 290);
        if (stack)
        {
            f.Host.ToastStackPosition = position;
        }

        var editor = new TextBox { Text = "Draft", Width = 180 };
        var task = positioned
            ? f.Session.Toasts.ShowAtAsync<int, string>(position, 1, _ => editor)
            : f.Session.Toasts.ShowAsync<int, string>(1, _ => editor);
        await f.LayoutAsync();
        editor.Focus().Should().BeTrue();
        var start = editor.TranslatePoint(default, f.Window)!.Value;
        var page = f.Opener.Bounds;

        // Act
        var keyboard = new Rect(0, 213, 480, 187);
        pane.SetOcclusion(keyboard);
        await f.LayoutAsync();
        var shifted = editor.TranslatePoint(default, f.Window)!.Value;
        var underlying = f.Opener.Bounds;
        pane.SetOcclusion(default, notify: !stack);
        insets.Change(default);
        await f.LayoutAsync();

        // Assert
        shifted.X.Should().BeApproximately(start.X, 1);
        shifted.Y.Should().BeGreaterThanOrEqualTo(0);
        (shifted.Y + editor.Bounds.Height).Should().BeLessThanOrEqualTo(keyboard.Y);
        editor.TranslatePoint(default, f.Window)!.Value.Should().Be(start);
        underlying.Should().Be(page);
        editor.IsFocused.Should().BeTrue();
        editor.Text.Should().Be("Draft");
        task.IsCompleted.Should().BeFalse();
    }

    [AvaloniaTheory]
    [InlineData(0)]
    [InlineData(150)]
    public async Task LongConfirmation_KeepsActionsReachableWhileTextScrolls(int occlusion)
    {
        // Arrange
        var pane = new TestInputPane();
        await using var f = new BottomSheetFixture(occlusion > 0 ? pane.Feature : null);
        f.Window.Width = 340;
        f.Window.Height = 380;
        var pending =
            f.Session.Dialogs.ConfirmAsync(string.Concat(Enumerable.Repeat("Proceed with this revision? ", 32)));
        await f.LayoutAsync();
        var dialog = f.Host.GetVisualDescendants().OfType<ContentPresenter>().Single(p => p.Name == "DialogPresenter");
        var buttons = dialog.GetVisualDescendants().OfType<Button>().Where(b => b.IsEffectivelyVisible).ToArray();

        // Act
        if (occlusion > 0)
        {
            pane.SetOcclusion(new Rect(0, 380 - occlusion, 340, occlusion));
        }

        await f.LayoutAsync();
        AvaloniaHeadlessPlatform.ForceRenderTimerTick(3);

        // Assert
        buttons.Should().HaveCount(3);
        foreach (var button in buttons)
        {
            var origin = button.TranslatePoint(default, f.Window)!.Value;
            origin.Y.Should().BeGreaterThanOrEqualTo(0);
            (origin.Y + button.Bounds.Height).Should().BeLessThanOrEqualTo(380 - occlusion);
            (origin.X + button.Bounds.Width).Should().BeLessThanOrEqualTo(340);
        }

        var viewer = dialog.GetVisualDescendants().OfType<ScrollViewer>()
            .Single(v => v.Extent.Height > v.Viewport.Height);
        var ok = buttons.Single(b => Equals(b.Content, "OK"));
        if (occlusion > 0)
        {
            viewer.Viewport.Height.Should().BePositive();
            pending.IsCompleted.Should().BeFalse();
            return;
        }

        var before = ok.TranslatePoint(default, f.Window);
        var center = viewer.TranslatePoint(new Rect(viewer.Bounds.Size).Center, f.Window)!.Value;
        using var id = f.Window.TouchBegin(center);
        f.Window.TouchMove(id, center - new Vector(0, 32));
        f.Window.TouchEnd(id, center - new Vector(0, 32));
        await f.LayoutAsync();
        viewer.Offset.Y.Should().BePositive();
        ok.TranslatePoint(default, f.Window).Should().Be(before);
        var tap = ok.TranslatePoint(new Rect(ok.Bounds.Size).Center, f.Window)!.Value;
        using var finger = f.Window.TouchBegin(tap);
        f.Window.TouchEnd(finger, tap);
        (await pending.WaitAsync(TimeSpan.FromSeconds(4))).Should().BeTrue();
    }

    [AvaloniaFact]
    public async Task TallDialog_FocusedEditorRemainsInResizedViewport()
    {
        // Arrange
        var pane = new TestInputPane();
        await using var f = new BottomSheetFixture(pane.Feature);
        var editor = new TextBox { Text = "Draft" };
        var body = new StackPanel { Children = { new Border { Height = 470 }, editor } };
        var task = f.Session.Dialogs.ShowAsync<int, string>(1, _ => body);
        await f.LayoutAsync();
        editor.Focus().Should().BeTrue();
        await f.LayoutAsync();

        // Act
        pane.SetOcclusion(new Rect(0, 210, 480, 190));
        await f.LayoutAsync();
        await f.LayoutAsync();

        // Assert
        var origin = editor.TranslatePoint(default, f.Window)!.Value;
        origin.Y.Should().BeGreaterThanOrEqualTo(0);
        (origin.Y + editor.Bounds.Height).Should().BeLessThanOrEqualTo(210);
        editor.IsFocused.Should().BeTrue();
        task.IsCompleted.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task TwoPositionedToasts_KeyboardDoesNotStackThemOnTopOfTheFocusedEditor()
    {
        // Arrange
        var pane = new TestInputPane();
        await using var f = new BottomSheetFixture(pane.Feature);
        var editor = new TextBox { Width = 160 };
        var second = new TextBox { Width = 160 };
        var one = f.Session.Toasts.ShowAtAsync<int, string>(new Point(30, 210), 1, _ => editor);
        var two = f.Session.Toasts.ShowAtAsync<int, string>(new Point(30, 304), 2, _ => second);
        await f.LayoutAsync();
        editor.Focus().Should().BeTrue();

        // Act
        pane.SetOcclusion(new Rect(0, 200, 480, 200));
        await f.LayoutAsync();

        // Assert
        var firstOrigin = editor.TranslatePoint(default, f.Window)!.Value;
        var secondOrigin = second.TranslatePoint(default, f.Window)!.Value;
        (firstOrigin.Y + editor.Bounds.Height).Should().BeLessThanOrEqualTo(200);
        secondOrigin.Should().NotBe(firstOrigin);
        one.IsCompleted.Should().BeFalse();
        two.IsCompleted.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task TallStack_KeyboardKeepsLastEditorVisible()
    {
        // Arrange
        var pane = new TestInputPane();
        await using var f = new BottomSheetFixture(pane.Feature);
        _ = f.Session.Toasts.ShowAsync("First");
        _ = f.Session.Toasts.ShowAsync("Second");
        var editor = new TextBox { Width = 160 };
        var task = f.Session.Toasts.ShowAsync<int, string>(1, _ => editor);
        await f.LayoutAsync();
        editor.Focus().Should().BeTrue();

        // Act
        pane.SetOcclusion(new Rect(0, 170, 480, 230));
        await f.LayoutAsync();
        await f.LayoutAsync();

        // Assert
        var point = editor.TranslatePoint(default, f.Window)!.Value;
        point.Y.Should().BeGreaterThanOrEqualTo(0);
        (point.Y + editor.Bounds.Height).Should().BeLessThanOrEqualTo(170);
        editor.IsFocused.Should().BeTrue();
        task.IsCompleted.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task PositionedToast_TallerThanKeyboardViewport_KeepsEditorReachable()
    {
        // Arrange
        var pane = new TestInputPane();
        await using var f = new BottomSheetFixture(pane.Feature);
        var editor = new TextBox { Width = 152 };
        var body = new StackPanel { Children = { new Border { Height = 115 }, editor } };
        var pending = f.Session.Toasts.ShowAtAsync<int, string>(new Point(28, 122), 1, _ => body);
        await f.LayoutAsync();
        editor.Focus().Should().BeTrue();
        await f.LayoutAsync();
        var original = editor.TranslatePoint(default, f.Window);

        // Act
        pane.SetOcclusion(new Rect(0, 156, 480, 244));
        await f.LayoutAsync();
        await f.LayoutAsync();
        var top = editor.TranslatePoint(default, f.Window)!.Value.Y;
        pane.SetOcclusion(default);
        await f.LayoutAsync();

        // Assert
        top.Should().BeGreaterThanOrEqualTo(0);
        (top + editor.Bounds.Height).Should().BeLessThanOrEqualTo(156);
        editor.TranslatePoint(default, f.Window).Should().Be(original);
        pending.IsCompleted.Should().BeFalse();
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task RotationWithKeyboard_ClampsTheEditorWithoutChangingTheRequestedPoint(bool stack)
    {
        // Arrange
        var pane = new TestInputPane();
        await using var f = new BottomSheetFixture(pane.Feature);
        f.Window.Width = 800;
        var origin = new Point(465, 50);
        if (stack)
        {
            f.Host.ToastStackPosition = origin;
        }

        var editor = new TextBox { Width = 160 };
        var task = stack
            ? f.Session.Toasts.ShowAsync<int, string>(1, _ => editor)
            : f.Session.Toasts.ShowAtAsync<int, string>(origin, 1, _ => editor);
        await f.LayoutAsync();
        editor.Focus().Should().BeTrue();
        pane.SetOcclusion(new Rect(0, 210, 800, 190));
        await f.LayoutAsync();
        var initial = editor.TranslatePoint(default, f.Window);

        // Act
        f.Window.Width = 350;
        await f.LayoutAsync();
        await f.LayoutAsync();
        var position = editor.TranslatePoint(default, f.Window)!.Value;
        f.Window.Width = 800;
        await f.LayoutAsync();

        // Assert
        position.X.Should().BeGreaterThanOrEqualTo(0);
        (position.X + editor.Bounds.Width).Should().BeLessThanOrEqualTo(350);
        editor.TranslatePoint(default, f.Window).Should().Be(initial);
        editor.IsFocused.Should().BeTrue();
        task.IsCompleted.Should().BeFalse();
    }
}

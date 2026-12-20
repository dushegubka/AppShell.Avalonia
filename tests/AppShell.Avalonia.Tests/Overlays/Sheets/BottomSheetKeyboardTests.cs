namespace AppShell.Avalonia.Tests.Overlays.Sheets;

using Support;
using global::AppShell.Avalonia.Tests.Overlays.SafeArea.Support;
using global::AppShell.Avalonia.Overlays.Results;
using global::AppShell.Avalonia.Overlays.Modals;
using AwesomeAssertions;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.VisualTree;

public sealed class BottomSheetKeyboardTests
{
    [AvaloniaTheory]
    [InlineData(true, true)]
    [InlineData(false, true)]
    [InlineData(false, false)]
    public async Task ChildSheet_KeyboardDisappears_RestoresViewportEvenWithoutAnimation(
        bool animationStarted, bool insetsFirst)
    {
        // Arrange
        var pane = new TestInputPane();
        var insets = new TestInsets();
        await using var f = new BottomSheetFixture(pane.Feature, insets.Feature);
        var editor = new TextBox { Text = "Draft" };
        var ready = new TaskCompletionSource<OverlayContext<int, string>>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var parent = f.Session.BottomSheets.ShowAsync<int, string>(1, context =>
        {
            ready.SetResult(context);
            return editor;
        });
        var owner = await ready.Task.WaitAsync(TimeSpan.FromSeconds(5));
        await f.LayoutAsync();
        var fullHeight = f.Drawer.Bounds.Height;
        var keyboard = new Rect(0, fullHeight - 160, f.Window.ClientSize.Width, 160);
        pane.SetOcclusion(keyboard);
        await f.LayoutAsync();
        f.Drawer.Bounds.Height.Should().BeApproximately(fullHeight - keyboard.Height, 1);

        // Act
        var child = owner.ShowChildAsync<int, bool>(2, _ => new Button(), ModalPresentation.BottomSheet);
        await f.LayoutAsync();
        if (insetsFirst)
        {
            insets.Change(default);
        }

        pane.SetOcclusion(default, notify: animationStarted);
        if (!insetsFirst)
        {
            insets.Change(default);
        }

        await f.LayoutAsync();

        // Assert
        f.Host.BottomSheet!.Content.Should().BeOfType<Button>();
        f.Drawer.Bounds.Height.Should().BeApproximately(fullHeight, 1);
        await f.Session.Navigation.GoBackAsync().WaitAsync(TimeSpan.FromSeconds(5));
        (await child.WaitAsync(TimeSpan.FromSeconds(5))).Should().BeOfType<OverlayResult<bool>.Closed>();
        pane.SetOcclusion(keyboard);
        await f.LayoutAsync();
        f.Host.BottomSheet!.Content.Should().BeSameAs(editor);
        f.Drawer.Bounds.Height.Should().BeApproximately(fullHeight - keyboard.Height, 1);
        editor.Text.Should().Be("Draft");
        parent.IsCompleted.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task KeyboardClosesBeforeFirstResize_LaterMeasureDoesNotApplyOldOcclusion()
    {
        // Arrange
        var pane = new TestInputPane();
        var insets = new TestInsets();
        await using var f = new BottomSheetFixture(pane.Feature, insets.Feature);
        var sheet = f.Session.BottomSheets.ShowAsync<int, string>(1, _ => new TextBox());
        await f.LayoutAsync();
        var initial = f.Drawer.Bounds;

        // Act
        pane.SetOcclusion(new Rect(0, 240, 480, 160));
        pane.SetOcclusion(default, notify: false);
        insets.Change(default);
        await f.LayoutAsync();

        // Assert
        f.Drawer.Bounds.Should().Be(initial);
        sheet.IsCompleted.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task AnimatedKeyboardClose_LeavesTheNativeResizeBehaviorAlone()
    {
        // Arrange
        var pane = new TestInputPane();
        var insets = new TestInsets();
        await using var f = new BottomSheetFixture(pane.Feature, insets.Feature);
        var sheet = f.Session.BottomSheets.ShowAsync<int, string>(1, _ => new TextBox());
        await f.LayoutAsync();
        var viewport = f.Drawer.GetVisualParent().Should().BeOfType<InputPaneAwareDecorator>().Which;
        pane.SetOcclusion(new Rect(0, 240, 480, 160));
        await f.LayoutAsync();
        var changed = false;
        viewport.PropertyChanged +=
            (_, change) => changed |= change.Property == InputPaneAwareDecorator.BehaviorProperty;

        // Act
        insets.Change(default);
        pane.SetOcclusion(default, duration: TimeSpan.FromMilliseconds(250));
        await f.LayoutAsync();

        // Assert
        changed.Should().BeFalse();
        viewport.Behavior.Should().Be(InputPaneAwareBehavior.Resize);
        sheet.IsCompleted.Should().BeFalse();
    }

    [AvaloniaTheory]
    [InlineData(120)]
    [InlineData(220)]
    public async Task InputPane_LeavesBottomSheetAboveKeyboardAndRestoresItsPosition(double keyboardHeight)
    {
        // Arrange
        var inputPane = new TestInputPane();
        await using var fixture = new BottomSheetFixture(inputPane.Feature);
        var editor = new TextBox { Text = "Draft" };
        var sheet = fixture.Session.BottomSheets.ShowAsync<int, string>(1, _ => editor);
        await fixture.LayoutAsync();
        var nativePane = fixture.Drawer.GetVisualDescendants().OfType<Panel>()
            .Should().ContainSingle(panel => panel.Name == "PART_PaneRoot" && panel.TemplatedParent is SplitView).Which;
        // The viewport assertions concern the final layout, independent of the native opening animation's clock.
        nativePane.Transitions = null;
        await fixture.LayoutAsync();
        var originalBottom = DrawerBottom();
        var keyboardTop = fixture.Window.ClientSize.Height - keyboardHeight;
        var originalHostBounds = fixture.Host.Bounds;

        // Act
        inputPane.SetOcclusion(new Rect(0, keyboardTop, fixture.Window.ClientSize.Width, keyboardHeight));
        await fixture.LayoutAsync();

        // Assert
        DrawerBottom().Should().BeApproximately(keyboardTop, 1);
        nativePane.MaxHeight.Should().BeApproximately(fixture.Drawer.Bounds.Height, 1);
        fixture.Host.Bounds.Should().Be(originalHostBounds);
        var editorTop = editor.TranslatePoint(default, fixture.Window)!.Value.Y;
        editorTop.Should().BeGreaterThanOrEqualTo(0);
        (editorTop + editor.Bounds.Height).Should().BeLessThanOrEqualTo(keyboardTop);
        sheet.IsCompleted.Should().BeFalse();

        // Act
        inputPane.SetOcclusion(default);
        await fixture.LayoutAsync();

        // Assert
        DrawerBottom().Should().BeApproximately(originalBottom, 1);
        fixture.Window.FocusManager.GetFocusedElement().Should().BeSameAs(editor);
        editor.Text.Should().Be("Draft");
        sheet.IsCompleted.Should().BeFalse();

        double DrawerBottom() =>
            fixture.Drawer.TranslatePoint(new Point(0, fixture.Drawer.Bounds.Height), fixture.Window)!.Value.Y;
    }
}

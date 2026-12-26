namespace AppShell.Avalonia.Tests.Overlays.Sheets;

using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Controls.Templates;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Input;
using global::Avalonia.VisualTree;
using AwesomeAssertions;
using global::AppShell.Avalonia.Overlays.BottomSheets;
using global::AppShell.Avalonia.Overlays.Hosting;
using global::AppShell.Avalonia.Overlays.Results;
using global::AppShell.Avalonia.Tests.Overlays.Sheets.Support;

public sealed class BottomSheetDetentTests
{
    [AvaloniaFact]
    public async Task Detents_ClosedOwnerCannotResizeTheNextSheet()
    {
        // Arrange
        await using var f = new BottomSheetFixture();
        var timeout = TimeSpan.FromSeconds(5);
        var detents = new BottomSheetDetents([0.3, 0.8]);
        var ready = new TaskCompletionSource<OverlayContext<int, int>>(TaskCreationOptions
            .RunContinuationsAsynchronously);
        var shown = f.Session.BottomSheets.ShowAsync<int, int>(1, context =>
        {
            ready.SetResult(context);
            return "first";
        }, detents);
        var form = await ready.Task.WaitAsync(timeout);
        await f.LayoutAsync();
        var first = form.BottomSheet!;
        (await first.TrySetDetentAsync(1).WaitAsync(timeout)).Should().BeTrue();
        form.Complete(1);
        await shown.WaitAsync(timeout);
        var active = f.Session.BottomSheets.ShowAsync<int, int>(2, _ => "second", detents);
        await f.LayoutAsync();

        // Act
        var moved = await first.TrySetDetentAsync(1).WaitAsync(timeout);

        // Assert
        moved.Should().BeFalse();
        form.BottomSheet.Should().BeNull();
        f.Drawer.DrawerLength.Should().BeApproximately(f.Drawer.Bounds.Height * 0.3, 1);
        (await f.Session.BottomSheets.TrySetCurrentDetentAsync(1).WaitAsync(timeout)).Should().BeTrue();
        active.IsCompleted.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task Detents_SetTheInitialHeightAndResizeTheSameSheet()
    {
        await using var fixture = new BottomSheetFixture();
        var editor = new TextBox { Text = "draft" };
        var detents = new BottomSheetDetents([0.35, 0.75]);
        var sheet = fixture.Session.BottomSheets.ShowAsync<int, string>(1, _ => editor, detents);
        await fixture.LayoutAsync();

        fixture.Drawer.DrawerLength.Should().BeApproximately(fixture.Drawer.Bounds.Height * 0.35, 1);
        (await fixture.Session.BottomSheets.TrySetCurrentDetentAsync(1)).Should().BeTrue();
        await fixture.LayoutAsync();

        fixture.Drawer.DrawerLength.Should().BeApproximately(fixture.Drawer.Bounds.Height * 0.75, 1);
        fixture.Host.BottomSheet!.Content.Should().BeSameAs(editor);
        sheet.IsCompleted.Should().BeFalse();
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Detents_CustomTemplate_OnlyTheMarkedHandleLimitsHeight(bool marked)
    {
        // Arrange
        await using var fixture = new BottomSheetFixture();
        const double handleHeight = 76;
        fixture.Host.BottomSheetTemplate = HandleTemplate(handleHeight, marked);
        var detents = new BottomSheetDetents([0.05, 0.75], 1);
        var sheet = fixture.Session.BottomSheets.ShowAsync<int, string>(1, static _ => "filter", detents);
        await fixture.LayoutAsync();

        // Act
        (await fixture.Session.BottomSheets.TrySetCurrentDetentAsync(0)).Should().BeTrue();
        await fixture.LayoutAsync();

        // Assert
        var fraction = fixture.Drawer.Bounds.Height * detents.Fractions[0];
        fixture.Drawer.DrawerLength.Should().BeApproximately(marked ? handleHeight : fraction, 1);
        sheet.IsCompleted.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task Detents_TemplateReplacement_UsesOnlyTheCurrentHandle()
    {
        // Arrange
        await using var fixture = new BottomSheetFixture();
        fixture.Host.BottomSheetTemplate = HandleTemplate(76, true);
        var detents = new BottomSheetDetents([0.05, 0.75]);
        var sheet = fixture.Session.BottomSheets.ShowAsync<int, string>(1, static _ => "filter", detents);
        await fixture.LayoutAsync();
        fixture.Drawer.DrawerLength.Should().BeApproximately(76, 1);

        // Act
        fixture.Host.BottomSheetTemplate = HandleTemplate(120, true);
        await fixture.LayoutAsync();
        var resized = fixture.Drawer.DrawerLength;
        fixture.Host.BottomSheetTemplate = HandleTemplate(120, false);
        await fixture.LayoutAsync();

        // Assert
        resized.Should().BeApproximately(120, 1);
        fixture.Drawer.DrawerLength.Should().BeApproximately(fixture.Drawer.Bounds.Height * detents.Fractions[0], 1);
        sheet.IsCompleted.Should().BeFalse();
    }

    private static IDataTemplate HandleTemplate(double height, bool marked) =>
        new FuncDataTemplate<object>((_, _) =>
        {
            var grip = new Thumb { Height = height };
            AppShellOverlayHost.SetIsBottomSheetResizeHandle(grip, marked);
            return new StackPanel { Children = { grip } };
        });

    [AvaloniaFact]
    public async Task Detents_SnapAfterDraggingTheNativeThumb()
    {
        await using var fixture = new BottomSheetFixture();
        var detents = new BottomSheetDetents([0.35, 0.75]);
        var sheet = fixture.Session.BottomSheets.ShowAsync<int, string>(1, static _ => "filter", detents);
        await fixture.LayoutAsync();
        var thumb = fixture.Drawer.GetVisualDescendants().OfType<Thumb>()
            .Should().ContainSingle(handle => AppShellOverlayHost.GetIsBottomSheetResizeHandle(handle)).Which;

        thumb.RaiseEvent(new VectorEventArgs { RoutedEvent = Thumb.DragStartedEvent, Vector = new Vector(2, 10) });
        thumb.RaiseEvent(new VectorEventArgs
        {
            RoutedEvent = Thumb.DragCompletedEvent,
            Vector = new Vector(2, 10 - fixture.Drawer.Bounds.Height * 0.4)
        });
        await fixture.LayoutAsync();

        fixture.Drawer.DrawerLength.Should().BeApproximately(fixture.Drawer.Bounds.Height * 0.75, 1);
        sheet.IsCompleted.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task Detents_FollowTheViewportAboveTheKeyboard()
    {
        var inputPane = new TestInputPane();
        await using var fixture = new BottomSheetFixture(inputPane.Feature);
        var editor = new TextBox { Text = "draft" };
        var sheet = fixture.Session.BottomSheets.ShowAsync<int, string>(1, _ => editor,
            new BottomSheetDetents([0.35, 0.75], 1));
        await fixture.LayoutAsync();
        var originalHeight = fixture.Drawer.DrawerLength;
        fixture.Window.FocusManager.GetFocusedElement().Should().BeSameAs(editor);

        var keyboardTop = fixture.Window.ClientSize.Height - 150;
        inputPane.SetOcclusion(new Rect(0, keyboardTop, fixture.Window.ClientSize.Width, 150));
        await fixture.LayoutAsync();

        fixture.Drawer.DrawerLength.Should().BeLessThan(originalHeight);
        fixture.Drawer.DrawerLength.Should().BeApproximately(fixture.Drawer.Bounds.Height * 0.75, 1);
        fixture.Host.BottomSheet!.Content.Should().BeSameAs(editor);
        sheet.IsCompleted.Should().BeFalse();
    }
}

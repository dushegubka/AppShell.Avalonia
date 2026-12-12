namespace AppShell.Avalonia.Tests.Overlays.Sheets;

using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Presenters;
using global::Avalonia.Headless;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Input;
using global::Avalonia.Styling;
using global::Avalonia.VisualTree;
using AwesomeAssertions;
using global::AppShell.Avalonia.Overlays.BottomSheets;
using global::AppShell.Avalonia.Tests.Overlays.Sheets.Support;

public sealed class BottomSheetTests
{
    [AvaloniaTheory]
    [InlineData(BottomSheetScrollMode.ExpandFirst, true)]
    [InlineData(BottomSheetScrollMode.ScrollFirst, false)]
    [InlineData(BottomSheetScrollMode.HandleOnly, false)]
    public async Task ScrollMode_ControlsWhetherToExpandOrScroll(BottomSheetScrollMode mode, bool expand)
    {
        // Arrange
        await using var fixture = new BottomSheetFixture();
        fixture.Host.BottomSheetScrollMode = mode;
        var pending = fixture.Session.BottomSheets.ShowAsync<int, string>(1,
            static _ => new Border { Height = 1400 }, new BottomSheetDetents([0.4, 0.7, 1]));
        await fixture.LayoutAsync();
        var pane = fixture.Drawer.GetVisualDescendants().OfType<Panel>()
            .Single(panel => panel.Name == "PART_PaneRoot" && panel.TemplatedParent is SplitView);
        pane.Transitions = null;
        await fixture.LayoutAsync();
        var scroll = fixture.Drawer.GetVisualDescendants().OfType<ScrollContentPresenter>()
            .Single(item => item.Extent.Height > 1000);
        var initial = fixture.Drawer.DrawerLength;

        // Act
        var id = ScrollGestureEventArgs.GetNextFreeId();
        scroll.RaiseEvent(new ScrollGestureEventArgs(id, new Vector(0, 60)));
        scroll.RaiseEvent(new ScrollGestureEventArgs(id, new Vector(0, 30)));
        scroll.RaiseEvent(new ScrollGestureEndedEventArgs(id));
        await fixture.LayoutAsync();

        // Assert
        fixture.Drawer.DrawerLength.Should().BeApproximately(expand ? fixture.Drawer.Bounds.Height * 0.7 : initial, 1);
        (scroll.Offset.Y > 0).Should().Be(!expand);
        pending.IsCompleted.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task ExpandFirst_ExpandsBeforeNestedViewerScrolls()
    {
        // Arrange
        await using var fixture = new BottomSheetFixture();
        fixture.Host.BottomSheetScrollMode = BottomSheetScrollMode.ExpandFirst;
        var nested = new ScrollViewer { Height = 100, Content = new Border { Height = 1400 } };
        var pending = fixture.Session.BottomSheets.ShowAsync<int, string>(1,
            _ => nested, new BottomSheetDetents([0.5, 0.9]));
        await fixture.LayoutAsync();
        var pane = fixture.Drawer.GetVisualDescendants().OfType<Panel>()
            .Single(panel => panel.Name == "PART_PaneRoot" && panel.TemplatedParent is SplitView);
        pane.Transitions = null;
        await fixture.LayoutAsync();

        // Act
        var start = nested.TranslatePoint(new Point(42, 80), fixture.Window)!.Value;
        using var pointer = fixture.Window.TouchBegin(start);
        fixture.Window.TouchMove(pointer, start - new Vector(0, 40));
        fixture.Window.TouchMove(pointer, start - new Vector(0, 65));
        fixture.Window.TouchEnd(pointer, start - new Vector(0, 65));
        await fixture.LayoutAsync();

        // Assert
        fixture.Drawer.DrawerLength.Should().BeApproximately(fixture.Drawer.Bounds.Height * 0.9, 1);
        nested.Offset.Y.Should().Be(0);
        pending.IsCompleted.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task AutoHeight_GrowsShrinksAndCapsContentAtTheViewport()
    {
        // Arrange
        await using var fixture = new BottomSheetFixture();
        fixture.Host.BottomSheetSizing = BottomSheetSizing.Content;
        fixture.Host.MaxBottomSheetHeight = 310;
        var body = new Border { Height = 50 };
        var shown = fixture.Session.BottomSheets.ShowAsync<int, string>(1, _ => body);
        await fixture.LayoutAsync();
        var original = fixture.Drawer.DrawerLength;

        // Act
        body.Height = 175;
        await fixture.LayoutAsync();

        // Assert
        original.Should().BeApproximately(82, 1);
        fixture.Drawer.DrawerLength.Should().BeApproximately(original + 125, 1);
        body.Height = 900;
        await fixture.LayoutAsync();
        fixture.Drawer.DrawerLength.Should().BeApproximately(310, 1);
        fixture.Window.Height = 240;
        await fixture.LayoutAsync();
        fixture.Drawer.DrawerLength.Should().BeLessThanOrEqualTo(240);
        body.Height = 50;
        await fixture.LayoutAsync();
        fixture.Drawer.DrawerLength.Should().BeApproximately(original, 1);
        shown.IsCompleted.Should().BeFalse();
    }
}

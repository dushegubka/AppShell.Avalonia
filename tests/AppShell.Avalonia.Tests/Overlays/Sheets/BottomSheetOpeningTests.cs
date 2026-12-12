namespace AppShell.Avalonia.Tests.Overlays.Sheets;

using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.VisualTree;
using AwesomeAssertions;
using global::AppShell.Avalonia.Overlays.BottomSheets;
using global::AppShell.Avalonia.Overlays.Results;
using global::AppShell.Avalonia.Tests.Overlays.Sheets.Support;

public sealed class BottomSheetOpeningTests
{
    [AvaloniaTheory]
    [InlineData(BottomSheetSizing.Content, false)]
    [InlineData(BottomSheetSizing.Content, true)]
    [InlineData(BottomSheetSizing.Fixed, false)]
    public async Task FirstOpen_StartsAtBottomWithTheFinalLength(BottomSheetSizing sizing, bool detents)
    {
        // Arrange
        await using var fixture = new BottomSheetFixture();
        fixture.Host.BottomSheetSizing = sizing;
        await fixture.LayoutAsync();
        var drawer = fixture.Drawer;
        double? initialLength = null;
        double? initialHeight = null;
        double? initialTop = null;
        drawer.PropertyChanged += (_, args) =>
        {
            if (args.Property != DrawerPage.IsOpenProperty || !drawer.IsOpen)
            {
                return;
            }

            // Observe the state at the start of the transition, independent of the render clock.
            var pane = drawer.GetVisualDescendants().OfType<Panel>().SingleOrDefault(panel =>
                panel.Name == "PART_PaneRoot" && panel.TemplatedParent is SplitView);
            initialLength = drawer.DrawerLength;
            initialHeight = pane?.Bounds.Height;
            initialTop = pane?.TranslatePoint(default, drawer)?.Y;
        };

        // Act
        var body = new Border { Height = 110 };
        var shown = detents
            ? fixture.Session.BottomSheets.ShowAsync<int, string>(1, _ => body, new BottomSheetDetents([0.6, 1]))
            : fixture.Session.BottomSheets.ShowAsync<int, string>(1, _ => body);
        await fixture.LayoutAsync();

        // Assert
        drawer.IsOpen.Should().BeTrue();
        initialHeight.Should().Be(0);
        initialTop.Should().Be(drawer.Bounds.Height);
        initialLength.Should().Be(drawer.DrawerLength);
        if (detents)
        {
            initialLength.Should().BeApproximately(drawer.Bounds.Height * 0.6, 1);
        }
        else if (sizing == BottomSheetSizing.Content)
        {
            initialLength.Should().BeApproximately(142, 1);
        }

        shown.IsCompleted.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task SheetReplacedDuringLayout_WaitsForTheReplacementToBeMeasured()
    {
        // Arrange
        await using var fixture = new BottomSheetFixture();
        fixture.Host.BottomSheetSizing = BottomSheetSizing.Content;
        await fixture.LayoutAsync();
        var drawer = fixture.Drawer;
        OverlayContext<int, int>? editor = null;
        var openingLengths = new List<double>();
        drawer.LayoutUpdated += CompleteFirst;
        drawer.PropertyChanged += (_, args) =>
        {
            if (args.Property == DrawerPage.IsOpenProperty && drawer.IsOpen)
            {
                openingLengths.Add(drawer.DrawerLength);
            }
        };

        // Act
        var first = fixture.Session.BottomSheets.ShowAsync<int, int>(1, context =>
        {
            editor = context;
            return new Border { Height = 110 };
        });
        var next = fixture.Session.BottomSheets.ShowAsync<int, int>(2, static _ => new Border { Height = 170 });
        await fixture.LayoutAsync();

        // Assert
        (await first.WaitAsync(TimeSpan.FromSeconds(5))).Should().Be(new OverlayResult<int>.Completed(42));
        openingLengths.Should().Equal(202d);
        next.IsCompleted.Should().BeFalse();

        void CompleteFirst(object? sender, EventArgs args)
        {
            if (drawer.IsVisible && drawer.IsArrangeValid && drawer.Bounds.Height > 0 && editor is not null)
            {
                drawer.LayoutUpdated -= CompleteFirst;
                editor.Complete(42);
            }
        }
    }

    [AvaloniaFact]
    public async Task CompletedDuringFirstMeasure_DoesNotOpenAnEmptyDrawer()
    {
        // Arrange
        await using var fixture = new BottomSheetFixture();
        fixture.Host.BottomSheetSizing = BottomSheetSizing.Content;
        await fixture.LayoutAsync();
        var drawer = fixture.Drawer;
        OverlayContext<int, int>? editor = null;
        fixture.Host.Resources["AppShell.Overlay.BottomSheetLength"] = 217d;
        var opened = false;
        drawer.PropertyChanged += (_, args) =>
        {
            if (args.Property == DrawerPage.DrawerLengthProperty && Math.Abs(drawer.DrawerLength - 142) < 1)
            {
                editor!.Complete(42);
            }

            if (args.Property == DrawerPage.IsOpenProperty && drawer.IsOpen)
            {
                opened = true;
            }
        };

        // Act
        var shown = fixture.Session.BottomSheets.ShowAsync<int, int>(1, context =>
        {
            editor = context;
            return new Border { Height = 110 };
        });
        await fixture.LayoutAsync();

        // Assert
        (await shown.WaitAsync(TimeSpan.FromSeconds(5))).Should().Be(new OverlayResult<int>.Completed(42));
        opened.Should().BeFalse();
        drawer.IsOpen.Should().BeFalse();
        drawer.Drawer.Should().BeNull();
        drawer.DrawerLength.Should().Be(217);
    }

    [AvaloniaFact]
    public async Task CompletedWhileMounting_DoesNotLeaveAnOrphanedSheet()
    {
        // Arrange
        await using var fixture = new BottomSheetFixture();
        await fixture.LayoutAsync();
        var drawer = fixture.Drawer;
        OverlayContext<int, int>? editor = null;
        drawer.PropertyChanged += (_, args) =>
        {
            if (args.Property == DrawerPage.DrawerProperty && drawer.Drawer is not null)
            {
                editor!.Complete(42);
            }
        };

        // Act
        var shown = fixture.Session.BottomSheets.ShowAsync<int, int>(1, context =>
        {
            editor = context;
            return new Border { Height = 110 };
        });
        await fixture.LayoutAsync();

        // Assert
        (await shown.WaitAsync(TimeSpan.FromSeconds(5))).Should().Be(new OverlayResult<int>.Completed(42));
        drawer.IsVisible.Should().BeFalse();
        drawer.Drawer.Should().BeNull();
    }
}

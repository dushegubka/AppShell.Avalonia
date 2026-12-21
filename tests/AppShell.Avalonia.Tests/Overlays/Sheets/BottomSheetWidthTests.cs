namespace AppShell.Avalonia.Tests.Overlays.Sheets;

using AwesomeAssertions;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Templates;
using global::Avalonia.Headless;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Input;
using global::Avalonia.Layout;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Overlays.BottomSheets;
using global::AppShell.Avalonia.Overlays.Hosting;
using global::AppShell.Avalonia.Overlays.Results;
using global::AppShell.Avalonia.Tests.Overlays.Sheets.Support;

public sealed class BottomSheetWidthTests
{
    private static readonly TimeSpan _timeout = TimeSpan.FromSeconds(5);

    [AvaloniaTheory]
    [InlineData(HorizontalAlignment.Left, 0)]
    [InlineData(HorizontalAlignment.Center, 160)]
    [InlineData(HorizontalAlignment.Right, 320)]
    [InlineData(HorizontalAlignment.Stretch, 160)]
    public async Task Alignment_ConstrainsOnlyTheSheetAndFitsNarrowWindows(HorizontalAlignment alignment, double x)
    {
        // Arrange
        await using var f = new BottomSheetFixture();
        f.Window.Width = 960;
        f.Host.MaxBottomSheetWidth = 640;
        f.Host.BottomSheetHorizontalAlignment = alignment;

        // Act
        var shown = f.Session.BottomSheets.ShowAsync<int, string>(1, static _ => "filter");
        await f.LayoutAsync().WaitAsync(_timeout);
        var pane = Pane(f);
        var wide = pane.Bounds;
        var hostWidth = f.Drawer.Bounds.Width;
        f.Window.Width = 420;
        await f.LayoutAsync().WaitAsync(_timeout);

        // Assert
        hostWidth.Should().BeApproximately(960, 1);
        wide.X.Should().BeApproximately(x, 1);
        wide.Width.Should().BeApproximately(640, 1);
        pane.Bounds.X.Should().BeApproximately(0, 1);
        pane.Bounds.Width.Should().BeApproximately(420, 1);
        shown.IsCompleted.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task LiveBinding_RepositionsAnOpenSheetWithoutReplacingContentOrChangingDetent()
    {
        // Arrange
        await using var f = new BottomSheetFixture();
        var source = new Border();
        using var width = f.Host.Bind(AppShellOverlayHost.MaxBottomSheetWidthProperty,
            source.GetObservable(Layoutable.MaxWidthProperty));
        using var alignment = f.Host.Bind(AppShellOverlayHost.BottomSheetHorizontalAlignmentProperty,
            source.GetObservable(Layoutable.HorizontalAlignmentProperty));
        var input = new TextBox { Text = "draft" };
        var shown = f.Session.BottomSheets.ShowAsync<int, string>(1, _ => input, new BottomSheetDetents([0.4, 0.8]));
        await f.LayoutAsync().WaitAsync(_timeout);
        var pane = Pane(f);
        var initialHeight = f.Drawer.DrawerLength;
        var initial = pane.Bounds;
        var detached = false;
        input.DetachedFromVisualTree += (_, _) => detached = true;

        // Act
        source.MaxWidth = 300;
        source.HorizontalAlignment = HorizontalAlignment.Right;
        await f.LayoutAsync().WaitAsync(_timeout);
        var right = pane.Bounds;
        source.HorizontalAlignment = HorizontalAlignment.Left;
        await f.LayoutAsync().WaitAsync(_timeout);
        var left = pane.Bounds;
        source.MaxWidth = double.PositiveInfinity;
        await f.LayoutAsync().WaitAsync(_timeout);

        // Assert
        initial.Width.Should().BeApproximately(480, 1);
        right.Width.Should().BeApproximately(300, 1);
        right.X.Should().BeApproximately(180, 1);
        left.X.Should().BeApproximately(0, 1);
        left.Width.Should().BeApproximately(300, 1);
        pane.Bounds.Width.Should().BeApproximately(480, 1);
        f.Drawer.DrawerLength.Should().Be(initialHeight);
        input.IsAttachedToVisualTree().Should().BeTrue();
        detached.Should().BeFalse();
        shown.IsCompleted.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task Content_CustomSurfaceReflowsAndKeepsTheHeightLimit()
    {
        // Arrange
        await using var f = new BottomSheetFixture();
        f.Host.BottomSheetSizing = BottomSheetSizing.Content;
        f.Host.MaxBottomSheetHeight = 120;
        var body = new WrapPanel();
        for (var index = 0; index < 4; index++)
        {
            body.Children.Add(new Border { Width = 100, Height = 40 });
        }

        f.Host.BottomSheetTemplate = new FuncDataTemplate<OverlayPresentation>((_, _) => body);
        var shown = f.Session.BottomSheets.ShowAsync<int, string>(1, static _ => new object());
        await f.LayoutAsync().WaitAsync(_timeout);
        var initial = f.Drawer.DrawerLength;

        // Act
        f.Host.MaxBottomSheetWidth = 220;
        await f.LayoutAsync().WaitAsync(_timeout);
        var wrapped = f.Drawer.DrawerLength;
        f.Host.MaxBottomSheetWidth = 150;
        await f.LayoutAsync().WaitAsync(_timeout);

        // Assert
        initial.Should().BeApproximately(40, 1);
        wrapped.Should().BeApproximately(80, 1);
        f.Drawer.DrawerLength.Should().BeApproximately(120, 1);
        Pane(f).Bounds.Width.Should().BeApproximately(150, 1);
        shown.IsCompleted.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task LimitedSheet_LeavesTheBackdropHittableBesideThePanel()
    {
        // Arrange
        await using var f = new BottomSheetFixture();
        f.Host.MaxBottomSheetWidth = 240;
        f.Host.BottomSheetHorizontalAlignment = HorizontalAlignment.Center;
        var shown = f.Session.BottomSheets.ShowAsync<int, string>(1, static _ => "filter");
        await f.LayoutAsync().WaitAsync(_timeout);
        Pane(f).Transitions = null;
        await f.LayoutAsync().WaitAsync(_timeout);
        AvaloniaHeadlessPlatform.ForceRenderTimerTick(2);
        Pane(f).Bounds.Height.Should().BeGreaterThan(30);

        // Act
        var point = new Point(30, f.Drawer.Bounds.Height - 30);
        f.Window.MouseDown(point, MouseButton.Left);
        f.Window.MouseUp(point, MouseButton.Left);

        // Assert
        (await shown.WaitAsync(_timeout)).Should().Be(new OverlayResult<string>.Closed(OverlayDismissal.Dismissed));
        f.Drawer.IsOpen.Should().BeFalse();
    }

    [AvaloniaTheory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(double.NaN)]
    [InlineData(double.NegativeInfinity)]
    public void InvalidWidth_RejectsValueAndPreservesDefaults(double value)
    {
        // Arrange
        var host = new AppShellOverlayHost();

        // Act
        Action set = () => host.MaxBottomSheetWidth = value;

        // Assert
        set.Should().Throw<ArgumentException>();
        host.MaxBottomSheetWidth.Should().Be(double.PositiveInfinity);
        host.BottomSheetHorizontalAlignment.Should().Be(HorizontalAlignment.Stretch);
    }

    [AvaloniaFact]
    public void InvalidAlignment_DoesNotChangeTheLastValidAlignment()
    {
        // Arrange
        var host = new AppShellOverlayHost { BottomSheetHorizontalAlignment = HorizontalAlignment.Right };

        // Act
        Action set = () => host.BottomSheetHorizontalAlignment = (HorizontalAlignment)99;

        // Assert
        set.Should().Throw<ArgumentException>();
        host.BottomSheetHorizontalAlignment.Should().Be(HorizontalAlignment.Right);
    }

    private static Panel Pane(BottomSheetFixture fixture) =>
        fixture.Drawer.GetVisualDescendants().OfType<Panel>()
            .Single(panel => panel.Name == "PART_PaneRoot" && panel.TemplatedParent is SplitView);
}

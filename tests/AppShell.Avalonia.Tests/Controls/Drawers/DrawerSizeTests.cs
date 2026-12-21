namespace AppShell.Avalonia.Tests.Controls.Drawers;

using AwesomeAssertions;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Templates;
using global::Avalonia.Headless;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Input;
using global::Avalonia.Layout;
using global::Avalonia.Markup.Xaml.Styling;
using global::Avalonia.Media;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Controls;
using Layouts;

public sealed class DrawerSizeTests
{
    [AvaloniaTheory]
    [InlineData(DrawerPlacement.Top, HorizontalAlignment.Left, 0)]
    [InlineData(DrawerPlacement.Top, HorizontalAlignment.Center, 240)]
    [InlineData(DrawerPlacement.Bottom, HorizontalAlignment.Right, 480)]
    [InlineData(DrawerPlacement.Bottom, HorizontalAlignment.Stretch, 240)]
    public async Task VerticalMotion_LimitsThePaneWithoutShrinkingTheHost(DrawerPlacement edge,
        HorizontalAlignment alignment, double x)
    {
        // Arrange
        await using var f = new LayoutFixture();
        f.Shell.TabStripPlacement = Dock.Top;
        var drawer = Create(edge);
        Drawer.SetMaxWidth(drawer, 360);
        Drawer.SetHorizontalAlignment(drawer, alignment);
        f.Shell.Drawers.Add(drawer);

        // Act
        f.Resize(840);
        var pane = Pane(drawer);
        var wide = pane.Bounds;
        f.Resize(330);

        // Assert
        wide.Width.Should().BeApproximately(360, 1);
        wide.X.Should().BeApproximately(x, 1);
        wide.Height.Should().BeApproximately(140, 1);
        pane.Bounds.Width.Should().BeApproximately(drawer.Bounds.Width, 1);
        pane.Bounds.X.Should().BeApproximately(0, 1);
        drawer.MaxWidth.Should().Be(double.PositiveInfinity);
        drawer.HorizontalAlignment.Should().Be(HorizontalAlignment.Stretch);
    }

    [AvaloniaTheory]
    [InlineData(DrawerPlacement.Left, VerticalAlignment.Bottom, 1)]
    [InlineData(DrawerPlacement.Right, VerticalAlignment.Center, 0.5)]
    [InlineData(DrawerPlacement.Right, VerticalAlignment.Top, 0)]
    public async Task SideDrawer_IsAlignedInsideTheAvailableHeight(DrawerPlacement edge,
        VerticalAlignment alignment, double offset)
    {
        // Arrange
        await using var f = new LayoutFixture();
        var drawer = Create(edge);
        Drawer.SetMaxHeight(drawer, 260);
        Drawer.SetVerticalAlignment(drawer, alignment);
        f.Shell.Drawers.Add(drawer);

        // Act
        f.Resize(840);
        var pane = Pane(drawer);

        // Assert
        pane.Bounds.Height.Should().BeApproximately(260, 1);
        pane.Bounds.Y.Should().BeApproximately((drawer.Bounds.Height - 260) * offset, 1);
        pane.Bounds.Width.Should().BeApproximately(140, 1);
    }

    [AvaloniaFact]
    public async Task Layout_ChangesAxisAndRestoresBaseValuesWithoutReplacingTheEditor()
    {
        // Arrange
        await using var f = new LayoutFixture();
        f.Shell.TabStripPlacement = Dock.Top;
        var uri = new Uri("avares://AppShell.Avalonia.Tests/Controls/Drawers/Workspace.axaml");
        var template = (IDataTemplate)new ResourceInclude(uri) { Source = uri }.Loaded["Sized"]!;
        var drawer = (DrawerPage)template.Build(null)!;
        var editor = drawer.Drawer;
        f.Shell.Drawers.Add(drawer);
        f.Resize(700);
        var pane = Pane(drawer);
        pane.Transitions = null;
        var initial = pane.Bounds;

        // Act
        f.Resize(900);
        var tablet = pane.Bounds;
        f.Resize(1150);
        var side = pane.Bounds;
        f.Shell.IsAdaptive = false;
        f.Resize(1150);

        // Assert
        initial.Width.Should().BeApproximately(500, 1);
        initial.X.Should().BeApproximately(200, 1);
        tablet.Width.Should().BeApproximately(640, 1);
        tablet.X.Should().BeApproximately(130, 1);
        side.Width.Should().BeApproximately(180, 1);
        side.Height.Should().BeApproximately(250, 1);
        side.Y.Should().BeApproximately(drawer.Bounds.Height - 250, 1);
        pane.Bounds.Width.Should().BeApproximately(500, 1);
        pane.Bounds.X.Should().BeApproximately(650, 1);
        drawer.Drawer.Should().BeSameAs(editor);
        drawer.IsOpen.Should().BeTrue();
    }

    [AvaloniaFact]
    public async Task Flyout_ClickBesideNarrowPanel_DismissesWithoutShrinkingBackdrop()
    {
        // Arrange
        await using var f = new LayoutFixture();
        f.Shell.TabStripPlacement = Dock.Top;
        var drawer = Create(DrawerPlacement.Top);
        f.Shell.Resources["AppShell.TopDrawerSlideDuration"] = TimeSpan.Zero;
        drawer.DrawerBehavior = DrawerBehavior.Flyout;
        drawer.BackdropBrush = Brushes.Red;
        Drawer.SetMaxWidth(drawer, 400);
        Drawer.SetHorizontalAlignment(drawer, HorizontalAlignment.Center);
        Drawer.SetBackdropScope(drawer, DrawerBackdropScope.Shell);
        f.Shell.Drawers.Add(drawer);
        f.Resize(940);
        AvaloniaHeadlessPlatform.ForceRenderTimerTick(2);
        var center = drawer.TranslatePoint(new Point(470, 65), f.Window)!.Value;
        var point = drawer.TranslatePoint(new Point(30, 65), f.Window)!.Value;

        // Act
        f.Window.InputHitTest(center).Should().BeSameAs(drawer.Drawer);
        f.Window.InputHitTest(point).Should().BeOfType<Border>().Which.Background.Should().BeSameAs(Brushes.Red);
        f.Window.MouseDown(point, MouseButton.Left);
        f.Window.MouseUp(point, MouseButton.Left);
        f.Resize(940);

        // Assert
        drawer.IsOpen.Should().BeFalse();
        drawer.Bounds.Width.Should().BeApproximately(940, 1);
    }

    [AvaloniaFact]
    public async Task RemovingRules_RevealsLatestBoundLimitAndAlignment()
    {
        // Arrange
        await using var f = new LayoutFixture();
        f.Shell.TabStripPlacement = Dock.Top;
        var drawer = Create(DrawerPlacement.Top);
        var source = new Border { MaxWidth = 390, HorizontalAlignment = HorizontalAlignment.Right };
        using var width = drawer.Bind(Drawer.MaxWidthProperty, source.GetObservable(Layoutable.MaxWidthProperty));
        using var alignment = drawer.Bind(Drawer.HorizontalAlignmentProperty,
            source.GetObservable(Layoutable.HorizontalAlignmentProperty));
        var layouts = Drawer.GetLayouts(drawer);
        layouts.Add(new DrawerLayout { MaxWidth = 520, HorizontalAlignment = HorizontalAlignment.Center });
        f.Shell.Drawers.Add(drawer);
        f.Resize(840);

        // Act
        source.MaxWidth = 250;
        source.HorizontalAlignment = HorizontalAlignment.Left;
        f.Resize(840);
        var overridden = Pane(drawer).Bounds;
        layouts.Clear();
        f.Resize(840);
        var bound = Pane(drawer).Bounds;
        source.HorizontalAlignment = HorizontalAlignment.Right;
        f.Resize(840);

        // Assert
        overridden.Width.Should().BeApproximately(520, 1);
        overridden.X.Should().BeApproximately(160, 1);
        bound.Width.Should().BeApproximately(250, 1);
        bound.X.Should().BeApproximately(0, 1);
        Pane(drawer).Bounds.X.Should().BeApproximately(590, 1);
    }

    [AvaloniaFact]
    public async Task SideDrawer_ShorterWindow_ClampsTheResizablePaneToItsHost()
    {
        // Arrange
        await using var f = new LayoutFixture();
        f.Shell.TabStripPlacement = Dock.Top;
        var drawer = Create(DrawerPlacement.Right);
        var layouts = Drawer.GetLayouts(drawer);
        layouts.Add(new DrawerLayout
        {
            MaxHeight = 640, VerticalAlignment = VerticalAlignment.Center, IsResizable = true
        });
        f.Shell.Drawers.Add(drawer);
        f.Resize(840);
        var pane = Pane(drawer);
        var initial = pane.Bounds.Height;

        // Act
        f.Window.Height = 390;
        f.Resize(840);

        // Assert
        initial.Should().BeGreaterThan(drawer.Bounds.Height);
        pane.Bounds.Height.Should().BeApproximately(drawer.Bounds.Height, 1);
        pane.Bounds.Width.Should().BeApproximately(140, 1);
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task LocalDrawer_UnboundedHost_MeasuresThePaneOnFirstLayoutAndAfterContentGrowth(bool vertical)
    {
        // Arrange
        await using var f = new LayoutFixture();
        var body = new Border { Width = 180, Height = 180 };
        var drawer = Create(vertical ? DrawerPlacement.Top : DrawerPlacement.Left);
        drawer.Drawer = body;
        Drawer.SetHorizontalAlignment(drawer, HorizontalAlignment.Center);
        Drawer.SetVerticalAlignment(drawer, VerticalAlignment.Center);
        var container = new StackPanel
        {
            Orientation = vertical ? Orientation.Horizontal : Orientation.Vertical,
            Children = { drawer }
        };
        drawer.Content = new Border();
        ((ContentPage)f.Main.CurrentPage!).Content = container;

        // Act
        f.Resize(840);
        var pane = Pane(drawer);
        var initial = pane.Bounds;
        body.Width = 260;
        body.Height = 260;
        f.Resize(840);

        // Assert
        (vertical ? initial.Width : initial.Height).Should().BeApproximately(180, 1);
        (vertical ? pane.Bounds.Width : pane.Bounds.Height).Should().BeApproximately(260, 1);
    }

    [AvaloniaTheory]
    [InlineData(-1)]
    [InlineData(double.NaN)]
    [InlineData(double.NegativeInfinity)]
    public void InvalidLimit_IsRejectedOnTheDrawerAndTheRule(double value)
    {
        // Arrange
        var drawer = new DrawerPage();

        // Act
        Action setWidth = () => Drawer.SetMaxWidth(drawer, value);
        Action setHeight = () => Drawer.SetMaxHeight(drawer, value);
        Action ruleWidth = () => _ = new DrawerLayout { MaxWidth = value };
        Action ruleHeight = () => _ = new DrawerLayout { MaxHeight = value };

        // Assert
        setWidth.Should().Throw<ArgumentException>();
        setHeight.Should().Throw<ArgumentException>();
        ruleWidth.Should().Throw<ArgumentOutOfRangeException>();
        ruleHeight.Should().Throw<ArgumentOutOfRangeException>();
    }

    private static DrawerPage Create(DrawerPlacement edge) => new()
    {
        DrawerPlacement = edge,
        DrawerLength = 140,
        DrawerBreakpointLength = 0,
        DrawerLayoutBehavior = DrawerLayoutBehavior.Overlay,
        Drawer = new Border { Background = Brushes.Blue },
        IsOpen = true
    };

    private static Panel Pane(DrawerPage drawer) =>
        drawer.GetVisualDescendants().OfType<Panel>().Single(panel => panel.Name == "PART_PaneRoot");
}

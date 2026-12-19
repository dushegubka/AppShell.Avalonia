namespace AppShell.Avalonia.Tests.Controls.Drawers;

using AwesomeAssertions;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Templates;
using global::Avalonia.Headless;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Input;
using global::Avalonia.Markup.Xaml.Styling;
using global::Avalonia.Media;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Tests.Controls.Layouts;

public sealed class DrawerBackdropTemplateTests
{
    [AvaloniaFact]
    public async Task ReplacingOpenTemplate_TracksClippedCustomHost_AndReleasesOldFrame()
    {
        // Arrange
        await using var f = new LayoutFixture();
        f.Shell.Header = new Border { Height = 50, Background = Brushes.Green };
        var drawer = Flyout(Brushes.Red);
        var editor = new TextBox { Text = "draft" };
        drawer.Drawer = editor;
        f.Shell.Drawers.Add(drawer);
        f.Resize(820);
        var first = Hit(f, 80, 10);

        // Act
        var uri = new Uri("avares://AppShell.Avalonia.Tests/Controls/Drawers/Workspace.axaml");
        f.Shell.Template = (IControlTemplate)new ResourceInclude(uri) { Source = uri }.Loaded["Clipped"]!;
        f.Resize(820);
        var top = Hit(f, 300, 10);
        var upperBrush = (top as Border)?.Background;
        var left = (Hit(f, 5, 200) as Border)?.Background;
        var right = (Hit(f, 810, 280) as Border)?.Background;
        var bottom = (Hit(f, 350, 574) as Border)?.Background;
        var pane = Hit(f, 80, 160);
        drawer.IsOpen = false;
        f.Resize(820);

        // Assert
        first.Should().NotBeNull();
        new[] { upperBrush, left, right, bottom }.Should().OnlyContain(brush => ReferenceEquals(brush, Brushes.Red));
        drawer.Drawer.Should().BeSameAs(editor);
        editor.Text.Should().Be("draft");
        (ReferenceEquals(pane, editor) || editor.IsVisualAncestorOf(pane!)).Should().BeTrue();
        Hit(f, 300, 10).Should().NotBeSameAs(top);
        first.IsAttachedToVisualTree().Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task ResizingHeaderAcrossBreakpoint_UpdatesBackdropWithoutDetachingPageOrDrawer()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var header = new Border { Height = 38, Background = Brushes.Blue };
        f.Shell.Header = header;
        var drawer = Flyout(Brushes.Red);
        Drawer.GetLayouts(drawer).Add(new DrawerLayout { MinWidth = 720, BackdropScope = DrawerBackdropScope.Content });
        f.Shell.Drawers.Add(drawer);
        f.Resize(720);
        var page = f.Main.CurrentPage;
        var detached = 0;
        drawer.DetachedFromVisualTree += (_, _) => detached++;

        // Act
        var wide = Hit(f, 80, 10);
        f.Resize(719);
        header.Height = 90;
        f.Resize(719);
        var covered = (Hit(f, 35, 75) as Border)?.Background;
        f.Resize(720);

        // Assert
        wide.Should().BeSameAs(header);
        covered.Should().BeSameAs(Brushes.Red);
        Hit(f, 35, 75).Should().BeSameAs(header);
        f.Main.CurrentPage.Should().BeSameAs(page);
        detached.Should().Be(0);
    }

    [AvaloniaFact]
    public async Task Back_AndRemoval_ExposeThePrecedingScope()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var header = new Border { Height = 46, Background = Brushes.Green };
        f.Shell.Header = header;
        var first = Flyout(Brushes.Red);
        var second = Flyout(Brushes.Blue);
        f.Shell.Drawers.Add(first);
        f.Shell.Drawers.Add(second);
        f.Resize(800);
        var upper = (Hit(f, 320, 24) as Border)?.Background;

        // Act
        Drawer.SetBackdropScope(second, DrawerBackdropScope.Content);
        f.Resize(800);
        var unshaded = Hit(f, 320, 24);
        var back = await f.Session.Navigation.GoBackAsync().WaitAsync(TimeSpan.FromSeconds(5));
        f.Resize(800);
        var lower = (Hit(f, 320, 24) as Border)?.Background;
        f.Shell.Drawers.Remove(first);
        f.Resize(800);

        // Assert
        upper.Should().BeSameAs(Brushes.Blue);
        unshaded.Should().BeSameAs(header);
        back.Should().Be(NavigationResult.Completed);
        second.IsOpen.Should().BeFalse();
        first.IsOpen.Should().BeTrue();
        lower.Should().BeSameAs(Brushes.Red);
        Hit(f, 320, 24).Should().BeSameAs(header);
    }

    [AvaloniaTheory]
    [InlineData(DrawerBehavior.Auto)]
    [InlineData(DrawerBehavior.Flyout)]
    public async Task FrameClick_OnlyDismissesTopDrawer(DrawerBehavior behavior)
    {
        // Arrange
        await using var f = new LayoutFixture();
        f.Shell.Footer = new Border { Background = Brushes.Black, Height = 50 };
        var first = Flyout(Brushes.Red);
        var second = Flyout(Brushes.Blue);
        second.DrawerBehavior = behavior;
        f.Shell.Drawers.Add(first);
        f.Shell.Drawers.Add(second);
        f.Resize(820);
        var point = f.Shell.TranslatePoint(new Point(310, 550), f.Window)!.Value;

        // Act
        AvaloniaHeadlessPlatform.ForceRenderTimerTick(2);
        f.Window.MouseDown(point, MouseButton.Left);
        f.Window.MouseUp(point, MouseButton.Left);
        f.Resize(820);

        // Assert
        first.IsOpen.Should().BeTrue();
        second.IsOpen.Should().BeFalse();
        (Hit(f, 310, 550) as Border)?.Background.Should().BeSameAs(Brushes.Red);
    }

    [AvaloniaTheory]
    [InlineData("Elevated", 30, 25)]
    [InlineData("Cropped", 320, 45)]
    [InlineData("Scaled", 750, 280)]
    public async Task ShellScope_CoversCustomFrameOutsideTheVisibleHost(string key, int x, int y)
    {
        // Arrange
        await using var f = new LayoutFixture();
        var uri = new Uri("avares://AppShell.Avalonia.Tests/Controls/Drawers/Workspace.axaml");
        f.Shell.Template = (IControlTemplate)new ResourceInclude(uri) { Source = uri }.Loaded[key]!;
        f.Shell.Drawers.Add(Flyout(Brushes.Red));

        // Act
        f.Resize(820);
        var target = Hit(f, x, y) as Border;

        // Assert
        target.Should().NotBeNull();
        target.Background.Should().BeSameAs(Brushes.Red);
    }

    [AvaloniaTheory]
    [InlineData(DrawerBackdropScope.Shell)]
    [InlineData(DrawerBackdropScope.Content)]
    public async Task ReplacedDrawerTemplate_OnlyExtendsTheNativeBackdropWhenRequested(DrawerBackdropScope scope)
    {
        // Arrange
        await using var f = new LayoutFixture();
        var uri = new Uri("avares://AppShell.Avalonia.Tests/Controls/Drawers/Workspace.axaml");
        var resources = new ResourceInclude(uri) { Source = uri }.Loaded;
        f.Shell.Template = (IControlTemplate)resources["Clipped"]!;
        var panel = Flyout(Brushes.Red);
        panel.Template = (IControlTemplate)resources["ToolPanel"]!;
        var editor = new Border { Background = Brushes.Blue };
        panel.Drawer = editor;
        Drawer.SetBackdropScope(panel, scope);
        f.Shell.Drawers.Add(panel);

        // Act
        f.Resize(820);
        var frame = Hit(f, 80, 14) as Border;
        var content = Hit(f, 430, 250) as Border;
        var pane = Hit(f, 80, 250);

        // Assert
        frame.Should().NotBeNull();
        content.Should().NotBeNull();
        frame.Background.Should().BeAssignableTo<ISolidColorBrush>().Which.Color.Should()
            .Be(scope == DrawerBackdropScope.Shell ? Colors.Red : Colors.Green);
        content.Background.Should().BeSameAs(Brushes.Red);
        pane.Should().BeSameAs(editor);
    }

    [AvaloniaFact]
    public async Task ShellScope_ChangingToSplitOrClosing_ReleasesBothFrameAndPointer()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var header = new Border { Height = 58, Background = Brushes.Blue };
        f.Shell.Header = header;
        var drawer = Flyout(Brushes.Red);
        drawer.DrawerBehavior = DrawerBehavior.Auto;
        f.Shell.Drawers.Add(drawer);
        f.Resize(820);

        // Act
        drawer.DrawerLayoutBehavior = DrawerLayoutBehavior.Split;
        f.Resize(820);
        var inline = Hit(f, 40, 25);
        drawer.DrawerLayoutBehavior = DrawerLayoutBehavior.Overlay;
        f.Resize(820);
        var shaded = (Hit(f, 40, 25) as Border)?.Background;
        drawer.IsOpen = false;
        f.Resize(820);

        // Assert
        inline.Should().BeSameAs(header);
        shaded.Should().BeSameAs(Brushes.Red);
        Hit(f, 40, 25).Should().BeSameAs(header);
    }

    [AvaloniaFact]
    public async Task LiveTransform_MoveWithoutRelayout_LeavesNoGap()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var drawer = Flyout(Brushes.Red);
        var translate = new TranslateTransform();
        drawer.Drawer = new Border { Background = Brushes.Blue };
        f.Shell.Drawers.Add(drawer);
        f.Resize(820);
        var host = (Panel)drawer.Parent!;
        host.RenderTransform = translate;

        // Act
        translate.X = 100;
        var shade = (Hit(f, 35, 200) as Border)?.Background;
        translate.X = 0;

        // Assert
        shade.Should().BeSameAs(Brushes.Red);
        Hit(f, 35, 200).Should().BeSameAs(drawer.Drawer);
    }

    [AvaloniaFact]
    public async Task LiveClip_MutatingTheHostClip_LeavesNoGap()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var drawer = Flyout(Brushes.Red);
        var clip = new RectangleGeometry(new Rect(0, 0, 820, 580));
        drawer.Drawer = new Border { Background = Brushes.Blue };
        f.Shell.Drawers.Add(drawer);
        f.Resize(820);
        var host = (Panel)drawer.Parent!;
        host.Clip = clip;

        // Act
        clip.Rect = new Rect(0, 60, 820, 520);
        var shade = (Hit(f, 35, 25) as Border)?.Background;
        host.Clip = null;

        // Assert
        shade.Should().BeSameAs(Brushes.Red);
        Hit(f, 35, 25).Should().BeSameAs(drawer.Drawer);
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task AsymmetricClip_MirrorsTogetherWithTheShell(bool initiallyMirrored)
    {
        // Arrange
        await using var f = new LayoutFixture();
        f.Shell.FlowDirection = initiallyMirrored ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
        var drawer = Flyout(Brushes.Red);
        drawer.Drawer = new Border { Background = Brushes.Blue };
        f.Shell.Drawers.Add(drawer);
        f.Resize(820);
        var host = (Panel)drawer.Parent!;
        host.Clip = new RectangleGeometry(new Rect(92, 0, 728, 580));

        // Act
        var before = Hit(f, 24, 200);
        f.Shell.FlowDirection = initiallyMirrored ? FlowDirection.LeftToRight : FlowDirection.RightToLeft;
        f.Resize(820);
        var after = Hit(f, 24, 200);

        // Assert
        before.Should().BeOfType<Border>().Which.Background.Should().BeSameAs(Brushes.Red);
        after.Should().BeOfType<Border>().Which.Background.Should().BeSameAs(Brushes.Red);
    }

    private static DrawerPage Flyout(IBrush brush)
    {
        var drawer = new DrawerPage
        {
            Drawer = "tools", DrawerLength = 180, DrawerPlacement = DrawerPlacement.Left,
            DrawerBehavior = DrawerBehavior.Flyout, BackdropBrush = brush, IsOpen = true
        };
        Drawer.SetBackdropScope(drawer, DrawerBackdropScope.Shell);
        return drawer;
    }

    private static Visual? Hit(LayoutFixture f, int x, int y)
    {
        AvaloniaHeadlessPlatform.ForceRenderTimerTick(2);
        Dispatcher.UIThread.RunJobs();
        AvaloniaHeadlessPlatform.ForceRenderTimerTick(2);
        return f.Window.InputHitTest(f.Shell.TranslatePoint(new Point(x, y), f.Window)!.Value) as Visual;
    }
}

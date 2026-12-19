namespace AppShell.Avalonia.Tests.Controls.Drawers;

using AwesomeAssertions;
using global::Avalonia;
using global::Avalonia.Animation;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Presenters;
using global::Avalonia.Controls.Templates;
using global::Avalonia.Headless;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Layout;
using global::Avalonia.Markup.Xaml.Styling;
using global::Avalonia.Media;
using global::Avalonia.Rendering.Composition;
using global::Avalonia.Styling;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Tests.Controls.Layouts;

public sealed class DrawerCompositionTests
{
    [AvaloniaTheory]
    [InlineData(DrawerPlacement.Top, 0, 100)]
    [InlineData(DrawerPlacement.Bottom, 0, -100)]
    [InlineData(DrawerPlacement.Left, 100, 0)]
    [InlineData(DrawerPlacement.Right, -100, 0)]
    public async Task Slide_DelegatesMovementToCompositionWithoutAnimatingTheLayoutTree(
        DrawerPlacement edge, int x, int y)
    {
        // Arrange
        await using var f = new LayoutFixture();
        var body = new Border();
        var drawer = new DrawerPage { Drawer = body, DrawerLength = 100, DrawerPlacement = edge };
        Drawer.SetTransition(drawer, new DrawerSlide { Duration = TimeSpan.FromMinutes(1) });
        f.Shell.Drawers.Add(drawer);
        f.Resize(820);

        // Act
        drawer.IsOpen = true;
        f.Resize(820);
        AvaloniaHeadlessPlatform.ForceRenderTimerTick(2);
        var surface = Surface(body);
        var composition = ElementComposition.GetElementVisual(surface)!;
        var offset = composition.Translation;
        var transform = (TranslateTransform)surface.RenderTransform!;
        var animated = transform.IsAnimating(TranslateTransform.XProperty) ||
                       transform.IsAnimating(TranslateTransform.YProperty);
        drawer.IsOpen = false;
        f.Resize(820);
        f.Shell.Drawers.Remove(drawer);

        // Assert
        offset.X.Should().BeApproximately(x, 1);
        offset.Y.Should().BeApproximately(y, 1);
        animated.Should().BeFalse();
        body.RenderTransform.Should().BeNull();
    }

    [AvaloniaFact]
    public async Task CompiledXaml_OpacityAndTranslation_RunTogetherWithoutUiAnimation()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var uri = new Uri("avares://AppShell.Avalonia.Tests/Controls/Drawers/Workspace.axaml");
        var template = (IDataTemplate)new ResourceInclude(uri) { Source = uri }.Loaded["Animated"]!;
        var drawer = (DrawerPage)template.Build(null)!;
        f.Shell.Drawers.Add(drawer);
        f.Resize(580);

        // Act
        drawer.IsOpen = true;
        f.Resize(580);
        AvaloniaHeadlessPlatform.ForceRenderTimerTick(2);

        // Assert
        var surface = Surface((Control)drawer.Drawer!);
        var composition = ElementComposition.GetElementVisual(surface)!;
        composition.Translation.Y.Should().BeApproximately(100, 1);
        surface.IsAnimating(Visual.OpacityProperty).Should().BeFalse();
        ((TranslateTransform)surface.RenderTransform!).IsAnimating(TranslateTransform.YProperty).Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task MixedLayoutAndFade_FallsBackAsOneAnimation()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var body = new Border();
        var drawer = new DrawerPage { Drawer = body, DrawerLength = 100, DrawerPlacement = DrawerPlacement.Top };
        var enter = new Animation
        {
            Duration = TimeSpan.FromMinutes(1),
            Children =
            {
                Frame(0, 0, 50),
                Frame(1, 1, 100)
            }
        };
        Drawer.SetTransition(drawer, new KeyFrameTransition { Enter = enter });
        f.Shell.Drawers.Add(drawer);
        f.Resize(820);

        // Act
        drawer.IsOpen = true;
        f.Resize(820);
        AvaloniaHeadlessPlatform.ForceRenderTimerTick(2);

        // Assert
        var surface = Surface(body);
        surface.IsAnimating(Visual.OpacityProperty).Should().BeTrue();
        surface.IsAnimating(Layoutable.HeightProperty).Should().BeTrue();
        ElementComposition.GetElementVisual(surface)!.Translation.Should().Be(default(Vector3D));
    }

    private static KeyFrame Frame(double cue, double alpha, double height) => new()
    {
        Cue = new Cue(cue),
        Setters = { new Setter(Visual.OpacityProperty, alpha), new Setter(Layoutable.HeightProperty, height) }
    };

    private static Decorator Surface(Control body) =>
        (Decorator)body.GetVisualAncestors().OfType<ContentPresenter>()
            .Single(p => p.Name == "PART_PanePresenter").GetVisualParent()!;
}

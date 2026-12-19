namespace AppShell.Avalonia.Tests.Controls.Drawers;

using AwesomeAssertions;
using global::Avalonia;
using global::Avalonia.Animation;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Presenters;
using global::Avalonia.Headless;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Media;
using global::Avalonia.Styling;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Tests.Controls.Layouts;

public sealed class DrawerAnimationFrameTests
{
    [Fact]
    public void DefaultSlide_EasesBothEndsWithoutOvershooting()
    {
        // Arrange
        var slide = new DrawerSlide();
        var easing = slide.Easing;

        // Act
        var start = easing.Ease(0.1);
        var middle = easing.Ease(0.5);
        var end = easing.Ease(0.9);

        // Assert
        start.Should().BeInRange(0, 0.1);
        middle.Should().BeApproximately(0.5, 0.05);
        end.Should().BeInRange(0.9, 1);
    }

    [AvaloniaTheory]
    [InlineData(FillMode.None)]
    [InlineData(FillMode.Forward)]
    public async Task KeyFrameEnter_KeepsTheFinalOpacityWhenRemovingTheTransform(FillMode fill)
    {
        // Arrange
        await using var f = new LayoutFixture();
        var body = new Border();
        var drawer = new DrawerPage { Drawer = body, DrawerLength = 100, DrawerPlacement = DrawerPlacement.Top };
        var transition = new KeyFrameTransition();
        Drawer.SetTransition(drawer, transition);
        f.Shell.Drawers.Add(drawer);
        f.Resize(820);
        drawer.IsOpen = true;
        f.Resize(820);
        var presenter = body.GetVisualAncestors().OfType<ContentPresenter>()
            .Single(p => p.Name == "PART_PanePresenter");
        var surface = (Decorator)presenter.GetVisualParent()!;
        drawer.IsOpen = false;
        f.Resize(820);
        double? opacity = null;
        surface.PropertyChanged += (_, e) =>
        {
            if (e.Property == Visual.RenderTransformProperty && e.NewValue is null)
            {
                opacity = surface.Opacity;
            }
        };
        transition.Enter = new Animation
        {
            Duration = TimeSpan.FromTicks(1),
            FillMode = fill,
            Children = { Frame(0, -16, 0), Frame(1, 0, 1) }
        };

        // Act
        drawer.IsOpen = true;
        f.Resize(820);
        AvaloniaHeadlessPlatform.ForceRenderTimerTick(4);
        f.Resize(820);

        // Assert
        body.IsEffectivelyVisible.Should().BeTrue();
        opacity.Should().Be(1);
        surface.RenderTransform.Should().BeNull();
        transition.Enter.FillMode.Should().Be(fill);
    }

    [AvaloniaTheory]
    [InlineData(FillMode.None)]
    [InlineData(FillMode.Forward)]
    public async Task KeyFrameExit_RetainsItsEndpointUntilHidden(FillMode fill)
    {
        // Arrange
        await using var f = new LayoutFixture();
        var body = new Border();
        var drawer = new DrawerPage { Drawer = body, DrawerLength = 100, DrawerPlacement = DrawerPlacement.Top };
        var exit = new Animation
        {
            Duration = TimeSpan.FromTicks(1),
            FillMode = fill,
            Children = { Frame(0, 0, 1), Frame(1, -24, 0) }
        };
        Drawer.SetTransition(drawer, new KeyFrameTransition { Exit = exit });
        f.Shell.Drawers.Add(drawer);
        f.Resize(820);
        drawer.IsOpen = true;
        f.Resize(820);
        var split = body.GetVisualAncestors().OfType<SplitView>().First();
        var surface = (Decorator)split.GetVisualDescendants().OfType<ContentPresenter>()
            .Single(p => p.Name == "PART_PanePresenter").GetVisualParent()!;
        double? opacity = null;
        double? y = null;
        split.PropertyChanged += (_, e) =>
        {
            if (e.Property == Visual.IsVisibleProperty && !split.IsVisible)
            {
                opacity = surface.Opacity;
                y = (surface.RenderTransform as TranslateTransform)?.Y;
            }
        };

        // Act
        drawer.IsOpen = false;
        AvaloniaHeadlessPlatform.ForceRenderTimerTick(4);
        f.Resize(820);

        // Assert
        body.IsEffectivelyVisible.Should().BeFalse();
        opacity.Should().Be(0);
        y.Should().Be(-24);
        exit.FillMode.Should().Be(fill);
        surface.Opacity.Should().Be(1);
        surface.RenderTransform.Should().BeNull();
    }

    private static KeyFrame Frame(double cue, double y, double opacity) => new()
    {
        Cue = new Cue(cue),
        Setters =
        {
            new Setter(TranslateTransform.YProperty, y),
            new Setter(Visual.OpacityProperty, opacity)
        }
    };
}

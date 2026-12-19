namespace AppShell.Avalonia.Tests.Controls.Drawers;

using AwesomeAssertions;
using global::Avalonia;
using global::Avalonia.Animation;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Templates;
using global::Avalonia.Headless;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Layout;
using global::Avalonia.Markup.Xaml.Styling;
using global::Avalonia.Media;
using global::Avalonia.Styling;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Tests.Controls.Layouts;

public sealed class KeyFrameTransitionTests
{
    [AvaloniaFact]
    public async Task Enter_CompiledAnimation_SeedsFirstFrameAndDoesNotMutateSharedKeyFrames()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var uri = new Uri("avares://AppShell.Avalonia.Tests/Controls/Drawers/Workspace.axaml");
        var template = (IDataTemplate)new ResourceInclude(uri) { Source = uri }.Loaded["Animated"]!;
        var drawer = (DrawerPage)template.Build(null)!;
        var body = (Control)drawer.Drawer!;
        var transition = (KeyFrameTransition)Drawer.GetTransition(drawer)!;
        var original = transition.Enter!.Children[0];
        f.Shell.Drawers.Add(drawer);
        f.Resize(580);

        // Act
        drawer.IsOpen = true;
        f.Window.UpdateLayout();
        var start = body.TranslatePoint(default, drawer)!.Value.Y;
        AvaloniaHeadlessPlatform.ForceRenderTimerTick(2);
        drawer.IsOpen = false;
        f.Resize(580);
        drawer.IsOpen = true;
        f.Resize(580);

        // Assert
        start.Should().BeApproximately(-100, 1);
        transition.Enter.Children[0].Should().BeSameAs(original);
        original.Setters.OfType<Setter>().Single(s => s.Property == TranslateTransform.YProperty).Value.Should()
            .Be(-100d);
        body.TranslatePoint(default, drawer)!.Value.Y.Should().BeApproximately(-100, 1);
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Start_InfiniteDirection_DoesNotStartEitherAnimation(bool infiniteExit)
    {
        // Arrange
        await using var f = new LayoutFixture();
        var outgoing = new Border();
        var incoming = new Border();
        ((ContentPage)f.Main.CurrentPage!).Content = new Grid { Children = { incoming, outgoing } };
        f.Resize(820);
        var transition = new KeyFrameTransition
        {
            Enter = Fade(!infiniteExit),
            Exit = Fade(infiniteExit)
        };
        using var cancellation = new CancellationTokenSource();
        var token = cancellation.Token;

        // Act
        Func<Task> run = () => transition.Start(outgoing, incoming, true, token).WaitAsync(TimeSpan.FromSeconds(2));

        // Assert
        try
        {
            await run.Should().ThrowAsync<InvalidOperationException>();
            AvaloniaHeadlessPlatform.ForceRenderTimerTick(2);
            outgoing.IsAnimating(Visual.OpacityProperty).Should().BeFalse();
            incoming.IsAnimating(Visual.OpacityProperty).Should().BeFalse();
        }
        finally
        {
            cancellation.Cancel();
        }
    }

    private static Animation Fade(bool infinite) => new()
    {
        Duration = TimeSpan.FromMinutes(1),
        IterationCount = infinite ? IterationCount.Infinite : new IterationCount(1),
        Children =
        {
            new KeyFrame { Cue = new Cue(0), Setters = { new Setter(Visual.OpacityProperty, 0d) } },
            new KeyFrame { Cue = new Cue(1), Setters = { new Setter(Visual.OpacityProperty, 1d) } }
        }
    };

    [AvaloniaFact]
    public async Task Exit_FillForward_DoesNotLeaveTheNextOpeningCollapsed()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var body = new Border();
        var drawer = new DrawerPage { Drawer = body, DrawerLength = 100, DrawerPlacement = DrawerPlacement.Top };
        var exit = new Animation
        {
            Duration = TimeSpan.FromTicks(1),
            FillMode = FillMode.Forward,
            Children =
            {
                new KeyFrame { Cue = new Cue(0), Setters = { new Setter(Layoutable.HeightProperty, 100d) } },
                new KeyFrame { Cue = new Cue(1), Setters = { new Setter(Layoutable.HeightProperty, 0d) } }
            }
        };
        Drawer.SetTransition(drawer, new KeyFrameTransition { Exit = exit });
        f.Shell.Drawers.Add(drawer);
        f.Resize(820);
        drawer.IsOpen = true;
        f.Resize(820);

        // Act
        drawer.IsOpen = false;
        AvaloniaHeadlessPlatform.ForceRenderTimerTick(4);
        f.Resize(820);
        var closed = !body.IsEffectivelyVisible;
        drawer.IsOpen = true;
        f.Resize(820);

        // Assert
        closed.Should().BeTrue();
        body.Bounds.Height.Should().Be(100);
        exit.FillMode.Should().Be(FillMode.Forward);
    }

    [AvaloniaFact]
    public async Task MissingExit_LeavesTheOutgoingSurfaceUnchanged()
    {
        // Arrange
        var transition = new KeyFrameTransition { Enter = new Animation { Duration = TimeSpan.FromMinutes(1) } };
        var body = new Border { Opacity = 0.75 };

        // Act
        await transition.Start(body, null, false, CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(2));

        // Assert
        body.Opacity.Should().Be(0.75);
        body.IsAnimating(Visual.OpacityProperty).Should().BeFalse();
    }
}

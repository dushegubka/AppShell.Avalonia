namespace AppShell.Avalonia.Tests.Controls.Drawers;

using AwesomeAssertions;
using global::Avalonia;
using global::Avalonia.Animation;
using global::Avalonia.Animation.Easings;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Presenters;
using global::Avalonia.Headless;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Media;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Tests.Controls.Layouts;

public sealed class DrawerTransitionLifetimeTests
{
    [AvaloniaTheory]
    [InlineData(DrawerPlacement.Top)]
    [InlineData(DrawerPlacement.Left)]
    public async Task LocalDrawer_FirstEntrance_UsesExpandedSize(DrawerPlacement edge)
    {
        // Arrange
        await using var f = new LayoutFixture();
        var body = new Border();
        var drawer = new DrawerPage { Drawer = body, DrawerLength = 100, DrawerPlacement = edge };
        Drawer.SetTransition(drawer, new DrawerSlide { Duration = TimeSpan.FromMinutes(1) });
        ((ContentPage)f.Main.CurrentPage!).Content = new Grid { Children = { drawer } };
        f.Resize(820);

        // Act
        drawer.IsOpen = true;
        f.Resize(820);

        // Assert
        var position = body.TranslatePoint(default, drawer)!.Value;
        (edge == DrawerPlacement.Top ? position.Y : position.X).Should().BeApproximately(-100, 1);
    }

    [AvaloniaFact]
    public async Task OpenBeforeLayout_UsesLatestTransitionAtFirstArrange()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var old = new PendingDrawerTransition();
        var current = new PendingDrawerTransition();
        var drawer = new DrawerPage { Drawer = new Border(), DrawerPlacement = DrawerPlacement.Top };
        Drawer.SetTransition(drawer, old);
        f.Shell.Drawers.Add(drawer);
        f.Resize(820);

        // Act
        drawer.IsOpen = true;
        Drawer.SetTransition(drawer, current);
        f.Resize(820);

        // Assert
        old.Calls.Should().BeEmpty();
        current.Calls.Should().ContainSingle();
        current.Calls.Single().Completion.SetResult();
    }

    [AvaloniaFact]
    public async Task Exit_DoesNotRemoveTemplatePresenterBindings()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var motion = new PendingDrawerTransition();
        var drawer = new DrawerPage { Drawer = new TextBox(), DrawerPlacement = DrawerPlacement.Top };
        Drawer.SetTransition(drawer, motion);
        f.Shell.Drawers.Add(drawer);
        f.Resize(820);
        drawer.IsOpen = true;
        f.Resize(820);
        var presenter = drawer.GetVisualDescendants().OfType<ContentPresenter>()
            .Single(p => p.Name == "PART_PanePresenter");
        var source = new Border { Opacity = 0.6, RenderTransform = new TranslateTransform(0, 7) };
        using var opacity = presenter.Bind(Visual.OpacityProperty, source.GetObservable(Visual.OpacityProperty));
        using var transform = presenter.Bind(Visual.RenderTransformProperty,
            source.GetObservable(Visual.RenderTransformProperty));

        // Act
        motion.Calls[0].Completion.SetResult();
        f.Resize(820);
        drawer.IsOpen = false;
        f.Resize(820);
        motion.Calls[1].Completion.SetResult();
        f.Resize(820);
        var retained = presenter.RenderTransform;
        source.Opacity = 0.5;
        source.RenderTransform = new TranslateTransform(0, 10);

        // Assert
        retained.Should().BeOfType<TranslateTransform>().Which.Y.Should().Be(7);
        presenter.RenderTransform.Should().BeSameAs(source.RenderTransform);
        presenter.Opacity.Should().Be(0.5);
    }

    [AvaloniaFact]
    public async Task CompactBottom_DoesNotLoseNativeHeightTransition()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var body = new Border();
        var motion = new PendingDrawerTransition();
        var drawer = new DrawerPage
        {
            Drawer = body, DrawerLength = 100, DrawerPlacement = DrawerPlacement.Bottom,
            CompactDrawerLength = 40, DrawerLayoutBehavior = DrawerLayoutBehavior.CompactInline
        };
        Drawer.SetTransition(drawer, motion);
        f.Shell.Drawers.Add(drawer);
        f.Resize(820);

        // Act
        drawer.IsOpen = true;
        f.Resize(820);
        var pane = body.GetVisualAncestors().OfType<Panel>().Single(control =>
            control.TemplatedParent is SplitView && control.Name == "PART_PaneRoot");

        // Assert
        motion.Calls.Should().BeEmpty();
        pane.Transitions.Should().ContainSingle();
    }

    [AvaloniaFact]
    public async Task Exit_FocusedTextBox_NoLongerReceivesKeyboardInput()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var motion = new PendingDrawerTransition();
        var body = new TextBox();
        var drawer = new DrawerPage { Drawer = body, DrawerPlacement = DrawerPlacement.Top };
        Drawer.SetTransition(drawer, motion);
        f.Shell.Drawers.Add(drawer);
        f.Resize(820);
        drawer.IsOpen = true;
        f.Resize(820);
        motion.Calls.Single().Completion.SetResult();
        f.Resize(820);
        body.Focus().Should().BeTrue();

        // Act
        drawer.IsOpen = false;
        f.Resize(820);

        // Assert
        body.IsEffectivelyVisible.Should().BeTrue();
        body.IsFocused.Should().BeFalse();
        motion.Calls.Last().Completion.SetResult();
    }

    [AvaloniaFact]
    public async Task SwitchFromFadeToSlide_ResumesOpacityOnReopen()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var motion = new PendingDrawerTransition();
        var drawer = new DrawerPage { Drawer = new Border(), DrawerPlacement = DrawerPlacement.Top };
        Drawer.SetTransition(drawer, motion);
        f.Shell.Drawers.Add(drawer);
        f.Resize(820);
        drawer.IsOpen = true;
        f.Resize(820);
        motion.Calls[0].Completion.SetResult();
        f.Resize(820);
        drawer.IsOpen = false;
        f.Resize(820);
        var exiting = motion.Calls[1].From!;
        exiting.Opacity = 0.3;
        exiting.RenderTransform = new TranslateTransform(0, -50);
        Drawer.SetTransition(drawer,
            new DrawerSlide { Duration = TimeSpan.FromMilliseconds(90), Easing = new LinearEasing() });
        var completed = new TaskCompletionSource<double>(TaskCreationOptions.RunContinuationsAsynchronously);

        // Act
        drawer.IsOpen = true;
        f.Resize(820);
        exiting.PropertyChanged += (_, change) =>
        {
            if (change.Property == Visual.RenderTransformProperty && change.NewValue is null)
            {
                completed.TrySetResult(exiting.Opacity);
            }
        };

        var startOpacity = exiting.Opacity;
        var uiAnimation = exiting.IsAnimating(Visual.OpacityProperty);
        AvaloniaHeadlessPlatform.ForceRenderTimerTick(4);
        f.Resize(820);
        motion.Calls[1].Completion.SetResult();
        var finalOpacity = await completed.Task.WaitAsync(TimeSpan.FromSeconds(2));

        // Assert
        startOpacity.Should().BeApproximately(0.3, 0.01);
        uiAnimation.Should().BeFalse();
        finalOpacity.Should().Be(1);
    }

    [AvaloniaFact]
    public async Task Detach_MisbehavingCancellationHandler_DoesNotBreakTheShell()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var motion = new PendingDrawerTransition();
        var drawer = new DrawerPage { Drawer = new Border() };
        Drawer.SetTransition(drawer, motion);
        f.Shell.Drawers.Add(drawer);
        f.Resize(820);
        drawer.IsOpen = true;
        f.Resize(820);
        var call = motion.Calls.Single();
        using var subscription = call.Token.Register(static () => throw new InvalidOperationException());

        // Act
        var drawers = f.Shell.Drawers;
        Action remove = () => drawers.Remove(drawer);

        // Assert
        remove.Should().NotThrow();
        f.Shell.Drawers.Should().BeEmpty();
        call.Completion.SetResult();
    }

    [AvaloniaFact]
    public async Task FailedExit_ReleasesSurfaceAndAllowsTheNextOpening()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var body = new Border();
        var motion = new PendingDrawerTransition();
        var drawer = new DrawerPage { Drawer = body, DrawerPlacement = DrawerPlacement.Top };
        Drawer.SetTransition(drawer, motion);
        f.Shell.Drawers.Add(drawer);
        f.Resize(820);
        drawer.IsOpen = true;
        f.Resize(820);
        motion.Calls[0].Completion.SetResult();
        f.Resize(820);

        // Act
        drawer.IsOpen = false;
        f.Resize(820);
        motion.Calls[1].Completion.SetException(new InvalidOperationException());
        f.Resize(820);
        var hidden = !body.IsEffectivelyVisible;
        Drawer.SetTransition(drawer, new CrossFade(TimeSpan.Zero));
        drawer.IsOpen = true;
        f.Resize(820);

        // Assert
        hidden.Should().BeTrue();
        motion.Calls[1].Token.IsCancellationRequested.Should().BeTrue();
        body.IsEffectivelyVisible.Should().BeTrue();
        body.Bounds.Height.Should().Be(drawer.DrawerLength);
    }

    [AvaloniaFact]
    public async Task LeavingLayoutDuringEnter_DefaultTopSlideDoesNotApplyTheOffsetTwice()
    {
        // Arrange
        await using var f = new LayoutFixture();
        f.Shell.Resources["AppShell.TopDrawerSlideDuration"] = TimeSpan.FromMinutes(1);
        var body = new Border();
        var motion = new PendingDrawerTransition();
        var drawer = new DrawerPage { Drawer = body, DrawerPlacement = DrawerPlacement.Top, DrawerLength = 100 };
        Drawer.GetLayouts(drawer).Add(new DrawerLayout { MinWidth = 720, Transition = motion });
        f.Shell.Drawers.Add(drawer);
        f.Resize(720);
        drawer.IsOpen = true;
        f.Resize(720);
        var surface = motion.Calls.Single().To!;
        surface.RenderTransform = new TranslateTransform(0, -46);
        surface.Opacity = 0.6;

        // Act
        f.Resize(719);
        drawer.IsOpen = false;
        f.Resize(719);
        motion.Calls.Single().Completion.SetResult();

        // Assert
        body.TranslatePoint(default, drawer)!.Value.Y.Should().BeApproximately(-46, 1);
        surface.Opacity.Should().BeApproximately(0.6, 0.01);
    }
}

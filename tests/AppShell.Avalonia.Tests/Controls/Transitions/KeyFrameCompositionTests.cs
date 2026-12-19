namespace AppShell.Avalonia.Tests.Controls.Transitions;

using AwesomeAssertions;
using global::Avalonia;
using global::Avalonia.Animation;
using global::Avalonia.Controls;
using global::Avalonia.Headless;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Media;
using global::Avalonia.Rendering.Composition;
using global::Avalonia.Styling;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Tests.Controls.Layouts;

public sealed class KeyFrameCompositionTests
{
    [AvaloniaFact]
    public async Task Start_IncomingAndOutgoing_UseIndependentCompositionAndRestoreOnCancellation()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var outgoing = new Border { Opacity = 0.8 };
        var incoming = new Border { Opacity = 0.7 };
        ((ContentPage)f.Main.CurrentPage!).Content = new Grid { Children = { incoming, outgoing } };
        f.Resize(820);
        var transition = new KeyFrameTransition
        {
            Enter = KeyFrameSamples.Move(100, 0), Exit = KeyFrameSamples.Move(0, -50)
        };
        using var lifetime = new CancellationTokenSource();
        var first = ElementComposition.GetElementVisual(incoming)!;
        var second = ElementComposition.GetElementVisual(outgoing)!;

        // Act
        var operation = transition.Start(outgoing, incoming, true, lifetime.Token);
        AvaloniaHeadlessPlatform.ForceRenderTimerTick(2);
        var firstOffset = first.Translation;
        var secondOffset = second.Translation;
        lifetime.Cancel();
        await operation.WaitAsync(TimeSpan.FromSeconds(2));

        // Assert
        firstOffset.X.Should().Be(100);
        secondOffset.X.Should().Be(-50);
        operation.IsCompletedSuccessfully.Should().BeTrue();
        first.Translation.Should().Be(default(Vector3D));
        second.Translation.Should().Be(default(Vector3D));
        incoming.Opacity.Should().Be(0.7);
        outgoing.Opacity.Should().Be(0.8);
        incoming.RenderTransform.Should().BeNull();
        outgoing.RenderTransform.Should().BeNull();
    }

    [AvaloniaFact]
    public async Task Start_UserEasing_RemainsOnTheUiThread()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var target = new Border();
        ((ContentPage)f.Main.CurrentPage!).Content = target;
        f.Resize(820);
        var animation = KeyFrameSamples.Move(100, 0);
        var easing = new UiThreadEasing();
        animation.Easing = easing;
        target.RenderTransform = new TranslateTransform();
        var transition = new KeyFrameTransition { Enter = animation };
        using var lifetime = new CancellationTokenSource();

        // Act
        var operation = transition.Start(null, target, true, lifetime.Token);
        f.Resize(820);
        AvaloniaHeadlessPlatform.ForceRenderTimerTick(4);
        f.Resize(820);
        var onUi = target.IsAnimating(Visual.OpacityProperty);
        lifetime.Cancel();
        await operation.WaitAsync(TimeSpan.FromSeconds(2));

        // Assert
        operation.IsFaulted.Should().BeFalse();
        easing.Calls.Should().BePositive();
        onUi.Should().BeTrue();
    }

    [AvaloniaFact]
    public async Task IntermediateLinearKeyframesAndSpeedRatio_AnimateOnTheCompositor()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var target = new Border();
        ((ContentPage)f.Main.CurrentPage!).Content = target;
        f.Resize(820);
        var transition = new KeyFrameTransition
        {
            Enter = new Animation
            {
                Duration = TimeSpan.FromMinutes(1),
                SpeedRatio = 2,
                Children =
                {
                    KeyFrameSamples.Frame(0, -40, 0), KeyFrameSamples.Frame(0.7, 4, 1), KeyFrameSamples.Frame(1, 0, 1)
                }
            }
        };
        using var lifetime = new CancellationTokenSource();

        // Act
        var operation = transition.Start(null, target, true, lifetime.Token);
        f.Resize(820);
        AvaloniaHeadlessPlatform.ForceRenderTimerTick(3);
        var translation = ElementComposition.GetElementVisual(target)!.Translation;
        var opacity = target.Opacity;
        lifetime.Cancel();
        await operation.WaitAsync(TimeSpan.FromSeconds(2));

        // Assert
        translation.X.Should().Be(-40);
        opacity.Should().Be(1);
        target.Opacity.Should().Be(1);
    }

    [AvaloniaFact]
    public async Task OpacityBinding_DoesNotAbortTheFadeAndRestoresItsLatestValue()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var source = new Border { Opacity = 0.7 };
        var target = new Border();
        using var binding = target.Bind(Visual.OpacityProperty, source.GetObservable(Visual.OpacityProperty));
        ((ContentPage)f.Main.CurrentPage!).Content = target;
        f.Resize(820);
        var transition = new KeyFrameTransition { Enter = KeyFrameSamples.Move(100, 0) };
        using var lifetime = new CancellationTokenSource();

        // Act
        var operation = transition.Start(null, target, true, lifetime.Token);
        f.Resize(820);
        var initial = target.Opacity;
        source.Opacity = 0.4;
        f.Resize(820);
        var busy = target.Opacity;
        lifetime.Cancel();
        await operation.WaitAsync(TimeSpan.FromSeconds(2));

        // Assert
        busy.Should().Be(initial);
        target.Opacity.Should().Be(0.4);
        source.Opacity = 0.8;
        target.Opacity.Should().Be(0.8);
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task TranslationBinding_HoldsOnlyTheAnimatedAxisAndRevealsItsLatestBase(bool horizontal)
    {
        // Arrange
        await using var f = new LayoutFixture();
        var axis = horizontal ? TranslateTransform.XProperty : TranslateTransform.YProperty;
        var other = horizontal ? TranslateTransform.YProperty : TranslateTransform.XProperty;
        var source = new TranslateTransform(40, 40);
        var position = new TranslateTransform();
        using var binding = position.Bind(axis, source.GetObservable(axis));
        using var second = position.Bind(other, source.GetObservable(other));
        var target = new Border { RenderTransform = position };
        ((ContentPage)f.Main.CurrentPage!).Content = target;
        f.Resize(820);
        var transition = new KeyFrameTransition
        {
            Enter = new Animation
            {
                Duration = TimeSpan.FromMinutes(1),
                Children =
                {
                    new KeyFrame { Cue = new Cue(0), Setters = { new Setter(axis, 100d) } },
                    new KeyFrame { Cue = new Cue(1), Setters = { new Setter(axis, 0d) } }
                }
            }
        };
        using var lifetime = new CancellationTokenSource();

        // Act
        var operation = transition.Start(null, target, true, lifetime.Token);
        f.Resize(820);
        source.X = 80;
        source.Y = 80;
        f.Resize(820);
        var moving = position.GetValue(axis);
        var unanimated = position.GetValue(other);
        lifetime.Cancel();
        await operation.WaitAsync(TimeSpan.FromSeconds(2));

        // Assert
        moving.Should().Be(40);
        unanimated.Should().Be(80);
        position.GetValue(axis).Should().Be(80);
        target.RenderTransform.Should().BeSameAs(position);
    }
}

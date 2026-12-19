namespace AppShell.Avalonia.Tests.Controls.Transitions;

using AwesomeAssertions;
using global::Avalonia.Animation;
using global::Avalonia.Controls;
using global::Avalonia.Headless;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Media;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Tests.Controls.Layouts;

public sealed class KeyFrameLifetimeTests
{
    [AvaloniaFact]
    public async Task DetachedTarget_DoesNotKeepTheTransitionAlive()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var target = new Border();
        var owner = (ContentPage)f.Main.CurrentPage!;
        owner.Content = target;
        f.Resize(820);
        var transition = new KeyFrameTransition { Enter = KeyFrameSamples.Move(100, 0) };
        using var lifetime = new CancellationTokenSource();

        // Act
        var operation = transition.Start(null, target, true, lifetime.Token);
        owner.Content = null;
        f.Resize(820);
        try
        {
            await operation.WaitAsync(TimeSpan.FromSeconds(2));
        }
        finally
        {
            lifetime.Cancel();
        }

        // Assert
        operation.IsCompletedSuccessfully.Should().BeTrue();
    }

    [AvaloniaFact]
    public async Task Detach_WithForwardFill_AppliesTheEndpoint()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var target = new Border { RenderTransform = new TranslateTransform() };
        var page = (ContentPage)f.Main.CurrentPage!;
        page.Content = target;
        f.Resize(820);
        var animation = KeyFrameSamples.Move(0, 76);
        animation.FillMode = FillMode.Forward;
        var transition = new KeyFrameTransition { Enter = animation };
        using var lifetime = new CancellationTokenSource();

        // Act
        var operation = transition.Start(null, target, true, lifetime.Token);
        f.Resize(820);
        AvaloniaHeadlessPlatform.ForceRenderTimerTick(2);
        page.Content = null;
        f.Resize(820);
        await operation.WaitAsync(TimeSpan.FromSeconds(2));

        // Assert
        operation.IsCompletedSuccessfully.Should().BeTrue();
        target.RenderTransform.Should().BeOfType<TranslateTransform>().Which.X.Should().Be(76);
    }

    [AvaloniaFact]
    public async Task Detach_WithApplicationTransformReplacement_DoesNotMutateTheReplacement()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var target = new Border { RenderTransform = new TranslateTransform(40, 0) };
        var page = (ContentPage)f.Main.CurrentPage!;
        page.Content = target;
        f.Resize(820);
        var animation = KeyFrameSamples.Move(100, 0);
        animation.FillMode = FillMode.Forward;
        var transition = new KeyFrameTransition { Enter = animation };
        var custom = new ScaleTransform(2, 2);

        // Act
        var operation = transition.Start(null, target, true, CancellationToken.None);
        f.Resize(820);
        target.RenderTransform = custom;
        page.Content = null;
        f.Resize(820);
        await operation.WaitAsync(TimeSpan.FromSeconds(2));

        // Assert
        target.RenderTransform.Should().BeSameAs(custom);
    }

    [AvaloniaFact]
    public async Task Cancel_WithForwardFill_UsesTheAnimatedPositionInsteadOfAddingTheOriginalOffset()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var position = new TranslateTransform(40, 0);
        var target = new Border { RenderTransform = position };
        ((ContentPage)f.Main.CurrentPage!).Content = target;
        f.Resize(820);
        var animation = KeyFrameSamples.Move(100, 0);
        animation.FillMode = FillMode.Forward;
        var transition = new KeyFrameTransition { Enter = animation };
        using var lifetime = new CancellationTokenSource();

        // Act
        var operation = transition.Start(null, target, true, lifetime.Token);
        lifetime.Cancel();
        await operation.WaitAsync(TimeSpan.FromSeconds(2));

        // Assert
        position.X.Should().BeApproximately(100, 1);
        target.RenderTransform.Should().BeSameAs(position);
    }

    [AvaloniaFact]
    public async Task FillWithoutInitialTransform_LeavesNativeTransformGroupForTheNextRotation()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var target = new Border();
        var page = (ContentPage)f.Main.CurrentPage!;
        page.Content = target;
        f.Resize(820);
        var animation = KeyFrameSamples.Move(0, 76);
        animation.FillMode = FillMode.Forward;
        var transition = new KeyFrameTransition { Enter = animation };
        using var lifetime = new CancellationTokenSource();

        // Act
        var operation = transition.Start(null, target, true, lifetime.Token);
        f.Resize(820);
        AvaloniaHeadlessPlatform.ForceRenderTimerTick(3);
        lifetime.Cancel();
        await operation.WaitAsync(TimeSpan.FromSeconds(2));

        // Assert
        var native = target.RenderTransform.Should().BeOfType<TransformGroup>().Which;
        native.Children.Should().Contain(x => x is RotateTransform);
        native.Children.Should().Contain(x => x is TranslateTransform);
    }
}

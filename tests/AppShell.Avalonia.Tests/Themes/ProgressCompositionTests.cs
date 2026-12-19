namespace AppShell.Avalonia.Tests.Themes;

using AwesomeAssertions;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Headless;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Rendering.Composition;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Tests.Controls.Layouts;

public sealed class ProgressCompositionTests
{
    [AvaloniaFact]
    public async Task Indeterminate_HiddenAncestor_SuspendsPulseUntilTheIndicatorReturns()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var bar = new ProgressBar { IsIndeterminate = true };
        var parent = new Border { Child = bar };
        ((ContentPage)f.Main.CurrentPage!).Content = parent;
        f.Resize(820);
        var indicator = bar.GetVisualDescendants().OfType<Border>().Single(x => x.Name == "PART_Indicator");
        var first = indicator.Opacity;
        var source = new Border { Opacity = 0.65 };
        using var binding = indicator.Bind(Visual.OpacityProperty, source.GetObservable(Visual.OpacityProperty));
        var active = indicator.Opacity;

        // Act
        parent.IsVisible = false;
        f.Resize(820);
        var hidden = indicator.Opacity;
        parent.IsVisible = true;
        f.Resize(820);
        var resumed = indicator.Opacity;
        bar.IsIndeterminate = false;
        parent.IsVisible = false;
        parent.IsVisible = true;
        f.Resize(820);

        // Assert
        first.Should().BeApproximately(0.3, 0.01);
        active.Should().BeApproximately(0.3, 0.01);
        hidden.Should().Be(0.65);
        resumed.Should().BeApproximately(0.3, 0.01);
        indicator.Opacity.Should().Be(0.65);
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Indeterminate_TogglesWithoutAnimatingTheUiPropertyOrLosingBaseOpacity(bool initiallyActive)
    {
        // Arrange
        await using var f = new LayoutFixture();
        var bar = new ProgressBar { IsIndeterminate = initiallyActive };
        ((ContentPage)f.Main.CurrentPage!).Content = bar;
        f.Resize(820);
        var indicator = bar.GetVisualDescendants().OfType<Border>().Single(x => x.Name == "PART_Indicator");

        // Act
        bar.IsIndeterminate = true;
        f.Resize(820);
        AvaloniaHeadlessPlatform.ForceRenderTimerTick(3);
        var activeOpacity = indicator.Opacity;
        bar.IsIndeterminate = false;
        f.Resize(820);
        AvaloniaHeadlessPlatform.ForceRenderTimerTick(2);

        // Assert
        activeOpacity.Should().BeApproximately(0.3, 0.01);
        indicator.Opacity.Should().Be(1);
        ElementComposition.GetElementVisual(indicator)!.Opacity.Should().Be(1);
    }
}

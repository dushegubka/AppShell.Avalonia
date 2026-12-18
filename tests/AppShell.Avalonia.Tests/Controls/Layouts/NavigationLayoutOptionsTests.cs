namespace AppShell.Avalonia.Tests.Controls.Layouts;

using AwesomeAssertions;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Controls;
using global::Avalonia.Layout;
using global::Avalonia.Styling;

public sealed class NavigationLayoutOptionsTests
{
    [AvaloniaTheory]
    [InlineData(-1)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void InvalidDimensions_FailBeforeAddingTheRule(double invalid)
    {
        // Arrange
        Action width = () => _ = new NavigationLayout { Width = invalid };
        Action height = () => _ = new NavigationLayout { Height = invalid };
        Action threshold = () => _ = new NavigationLayout { MinWidth = invalid };

        // Act
        var widthError = width.Should().Throw<ArgumentOutOfRangeException>();
        var heightError = height.Should().Throw<ArgumentOutOfRangeException>();

        // Assert
        widthError.Which.ActualValue.Should().Be(invalid);
        heightError.Which.ActualValue.Should().Be(invalid);
        threshold.Should().Throw<ArgumentOutOfRangeException>();
    }

    [AvaloniaFact]
    public async Task SurfaceTheme_OverridesDefaults_ExplicitRuleOverridesTheme()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var theme = new ControlTheme(typeof(Border))
        {
            Setters =
            {
                new Setter(Layoutable.WidthProperty, 117d),
                new Setter(Layoutable.VerticalAlignmentProperty, VerticalAlignment.Bottom),
                new Setter(Border.CornerRadiusProperty, new CornerRadius(8)),
                new Setter(Layoutable.MarginProperty, new Thickness(2))
            }
        };
        f.Shell.NavigationLayouts.Add(new NavigationLayout
        {
            Menu = NavigationMenu.Rail, Placement = Dock.Left, IsFloating = true, Theme = theme,
            Margin = new Thickness(14)
        });

        // Act
        f.Resize(780);
        var border = f.Shell.GetVisualDescendants().OfType<Border>().Single(b => b.Theme == theme);

        // Assert
        border.Width.Should().Be(117);
        border.VerticalAlignment.Should().Be(VerticalAlignment.Bottom);
        border.CornerRadius.Should().Be(new CornerRadius(8));
        border.Margin.Should().Be(new Thickness(14));
    }

    [AvaloniaFact]
    public async Task ReplacingAndRemovingEqualThresholds_ReappliesTheWinningRule()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var rules = f.Shell.NavigationLayouts;
        rules.Add(new NavigationLayout { Placement = Dock.Bottom, Menu = NavigationMenu.Bar });
        rules.Add(new NavigationLayout { Placement = Dock.Right, Menu = NavigationMenu.Sidebar });
        f.Resize(610);

        // Act
        var last = f.Shell.NavigationMenu;
        rules[1] = new NavigationLayout { Placement = Dock.Top, Menu = NavigationMenu.Tabs };
        var replacement = f.Shell.NavigationMenu;
        rules.RemoveAt(1);

        // Assert
        last.Should().Be(NavigationMenu.Sidebar);
        replacement.Should().Be(NavigationMenu.Tabs);
        f.Shell.NavigationMenu.Should().Be(NavigationMenu.Bar);
        f.Shell.TabStripPlacement.Should().Be(Dock.Bottom);
    }
}

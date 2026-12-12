namespace AppShell.Avalonia.Tests.Overlays.Sheets;

using global::AppShell.Avalonia.Tests.Overlays.Sheets.Support;
using AwesomeAssertions;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Input;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Layout;
using global::Avalonia.Media;
using global::Avalonia.Styling;
using global::Avalonia.VisualTree;

public sealed class BottomSheetHandleTests
{
    [AvaloniaFact]
    public async Task Handle_IsHiddenByDefaultAndRespondsToHostToggle()
    {
        // Arrange
        await using var fixture = new BottomSheetFixture();
        var sheet = fixture.Session.BottomSheets.ShowAsync<int, string>(1, static _ => "filter");
        await fixture.LayoutAsync();
        var handle = fixture.Drawer.GetVisualDescendants().OfType<Border>()
            .Should().ContainSingle(control => control.Name == "BottomSheetHandle").Which;

        // Assert
        handle.IsEffectivelyVisible.Should().BeFalse();

        // Act
        fixture.Host.ShowBottomSheetHandle = true;
        await fixture.LayoutAsync();

        // Assert
        handle.IsEffectivelyVisible.Should().BeTrue();
        handle.IsHitTestVisible.Should().BeFalse();
        handle.Bounds.Width.Should().Be(36);
        handle.Bounds.Height.Should().Be(4);

        // Act
        fixture.Host.ShowBottomSheetHandle = false;
        await fixture.LayoutAsync();

        // Assert
        handle.IsEffectivelyVisible.Should().BeFalse();
        sheet.IsCompleted.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task Handle_UsesTheControlThemeSuppliedByItsHost()
    {
        // Arrange
        await using var fixture = new BottomSheetFixture();
        var brush = Brushes.Coral;
        fixture.Host.ShowBottomSheetHandle = true;
        fixture.Host.BottomSheetHandleTheme = new ControlTheme(typeof(Border))
        {
            Setters =
            {
                new Setter(InputElement.FocusableProperty, true),
                new Setter(Layoutable.WidthProperty, 52d),
                new Setter(Layoutable.HeightProperty, 6d),
                new Setter(Layoutable.HorizontalAlignmentProperty, HorizontalAlignment.Center),
                new Setter(Border.CornerRadiusProperty, new CornerRadius(3)),
                new Setter(Border.BackgroundProperty, brush)
            }
        };

        // Act
        var editor = new TextBox();
        var sheet = fixture.Session.BottomSheets.ShowAsync<int, string>(1, _ => editor);
        await fixture.LayoutAsync();
        var handle = fixture.Drawer.GetVisualDescendants().OfType<Border>()
            .Should().ContainSingle(control => control.Name == "BottomSheetHandle").Which;

        // Assert
        handle.IsEffectivelyVisible.Should().BeTrue();
        handle.Focusable.Should().BeFalse();
        fixture.Window.FocusManager!.GetFocusedElement().Should().BeSameAs(editor);
        handle.Bounds.Width.Should().Be(52);
        handle.Bounds.Height.Should().Be(6);
        handle.CornerRadius.Should().Be(new CornerRadius(3));
        handle.Background.Should().BeSameAs(brush);
        sheet.IsCompleted.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task Handle_DefaultBrushFollowsThemeVariant()
    {
        // Arrange
        await using var fixture = new BottomSheetFixture();
        fixture.Window.RequestedThemeVariant = ThemeVariant.Light;
        fixture.Host.ShowBottomSheetHandle = true;
        var sheet = fixture.Session.BottomSheets.ShowAsync<int, string>(1, static _ => "filter");
        await fixture.LayoutAsync();
        var handle = fixture.Drawer.GetVisualDescendants().OfType<Border>()
            .Should().ContainSingle(control => control.Name == "BottomSheetHandle").Which;
        var light = handle.Background.Should().BeAssignableTo<ISolidColorBrush>().Which.Color;

        // Act
        fixture.Window.RequestedThemeVariant = ThemeVariant.Dark;
        await fixture.LayoutAsync();

        // Assert
        handle.Background.Should().BeAssignableTo<ISolidColorBrush>().Which.Color.Should().NotBe(light);
        sheet.IsCompleted.Should().BeFalse();
    }
}

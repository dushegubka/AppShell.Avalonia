namespace AppShell.Avalonia.Tests.Themes;

using AwesomeAssertions;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Headless;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Input;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Tests.Controls.Layouts;

public sealed class TouchTargetTests
{
    [AvaloniaTheory]
    [InlineData(48)]
    [InlineData(40)]
    public async Task Controls_RespectSharedTargetAndHitArea(int size)
    {
        // Arrange
        await using var f = new LayoutFixture();
        if (size != 48)
        {
            f.Window.Resources["Shell.TouchTargetSize"] = (double)size;
        }

        var check = new CheckBox { Content = "Accept" };
        var body = new StackPanel
        {
            Children =
            {
                check, new ToggleSwitch(), new NumericUpDown(), new ListBox { ItemsSource = new[] { "Row" } },
                new Button { Content = "×" }, new ComboBox(), new TextBox(), new DatePicker(), new TimePicker()
            }
        };
        f.Window.Content = body;
        f.Window.Width = 400;
        f.Resize(400);
        AvaloniaHeadlessPlatform.ForceRenderTimerTick(3);

        // Act
        var point = check.TranslatePoint(new Point(18, 2), f.Window)!.Value;
        using var id = f.Window.TouchBegin(point);
        f.Window.TouchEnd(id, point);
        var targets = body.GetVisualDescendants().OfType<Control>()
            .Where(x => x.IsEffectivelyVisible && x is Button or TextBox or ListBoxItem or ComboBox)
            .ToArray();

        // Assert
        check.IsChecked.Should().BeTrue();
        targets.Should().Contain(t => t is ListBoxItem);
        targets.Should().Contain(t => t is RepeatButton);
        foreach (var target in targets)
        {
            target.Bounds.Height.Should().BeGreaterThanOrEqualTo(size, target.GetType().Name);
            target.Bounds.Width.Should().BeGreaterThanOrEqualTo(size, target.GetType().Name);
            var p = target.TranslatePoint(new Point(target.Bounds.Width / 2, 2), f.Window)!.Value;
            var hit = f.Window.InputHitTest(p) as Visual;
            (hit == target || hit?.GetVisualAncestors().Contains(target) == true)
                .Should().BeTrue(target.GetType().Name);
        }
    }

    [AvaloniaFact]
    public async Task NavigationBack_FitsBarWithoutClipping()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var nav = new NavigationPage { PageTransition = null };
        f.Window.Content = nav;
        f.Resize(400);
        var timeout = TimeSpan.FromSeconds(4);
        await nav.PushAsync(new ContentPage()).WaitAsync(timeout);

        // Act
        await nav.PushAsync(new ContentPage()).WaitAsync(timeout);
        f.Resize(400);
        var back = nav.GetVisualDescendants().OfType<Button>().Single(x => x.Name == "PART_BackButton");

        // Assert
        back.IsEffectivelyVisible.Should().BeTrue();
        back.Bounds.Height.Should().BeGreaterThanOrEqualTo(48);
        back.Bounds.Width.Should().BeGreaterThanOrEqualTo(48);
        back.Bounds.Height.Should().BeLessThanOrEqualTo(nav.EffectiveBarHeight);
    }
}

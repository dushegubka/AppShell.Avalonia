namespace AppShell.Avalonia.Tests.Themes;

using AwesomeAssertions;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Headless;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Media;
using global::Avalonia.Styling;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Tests.Controls.Layouts;
using global::AppShell.Avalonia.Tests.Platform;

public sealed class PickerScrollTests
{
    [AvaloniaTheory]
    [InlineData(true, DateTimePickerPanelType.Day)]
    [InlineData(true, DateTimePickerPanelType.Month)]
    [InlineData(true, DateTimePickerPanelType.Year)]
    [InlineData(false, DateTimePickerPanelType.Hour)]
    [InlineData(false, DateTimePickerPanelType.Minute)]
    [InlineData(false, DateTimePickerPanelType.Second)]
    [InlineData(false, DateTimePickerPanelType.TimePeriod)]
    public async Task DragPicker_AdvancesAndSnapsJustTheTouchedColumn(bool date, DateTimePickerPanelType type)
    {
        // Arrange
        await using var f = new LayoutFixture();
        var panel = Arrange(f, date, type);
        var other = f.Window.GetVisualDescendants().OfType<DateTimePickerPanel>()
            .First(p => p != panel && p.IsEffectivelyVisible);
        var old = panel.SelectedValue;
        var untouched = other.SelectedValue;
        var point = panel.TranslatePoint(new Rect(panel.Bounds.Size).Center, f.Window)!.Value;

        // Act
        using var finger = f.Window.TouchBegin(point);
        var end = point - new Vector(0, panel.ItemHeight + 6);
        f.Window.TouchMove(finger, end);
        f.Window.TouchEnd(finger, end);
        f.Window.UpdateLayout();

        // Assert
        panel.SelectedValue.Should().Be(old + 1);
        (panel.Offset.Y % panel.ItemHeight).Should().BeApproximately(0, 0.01);
        other.SelectedValue.Should().Be(untouched);
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task WheelAndPen_ChangePickerValue(bool pen)
    {
        // Arrange
        await using var f = new LayoutFixture();
        var panel = Arrange(f, true, DateTimePickerPanelType.Day);
        var point = panel.TranslatePoint(new Rect(panel.Bounds.Size).Center, f.Window)!.Value;
        var before = panel.SelectedValue;

        // Act
        if (pen)
        {
            PenInput.Drag(f.Window, point, new Vector(0, -panel.ItemHeight - 8));
        }
        else
        {
            f.Window.MouseWheel(point, new Vector(0, -1));
        }

        f.Window.UpdateLayout();

        // Assert
        panel.SelectedValue.Should().BeGreaterThan(before);
    }

    [AvaloniaTheory]
    [InlineData(true, DateTimePickerPanelType.Year)]
    [InlineData(false, DateTimePickerPanelType.TimePeriod)]
    public async Task BoundedColumns_ReachBothEndsWithoutWrapping(bool date, DateTimePickerPanelType type)
    {
        // Arrange
        await using var f = new LayoutFixture();
        var panel = Arrange(f, date, type);
        panel.SelectedValue = panel.MaximumValue - 1;
        f.Window.UpdateLayout();
        var point = panel.TranslatePoint(new Rect(panel.Bounds.Size).Center, f.Window)!.Value;

        // Act
        f.Window.MouseWheel(point, new Vector(0, -1));
        var last = panel.SelectedValue;
        f.Window.MouseWheel(point, new Vector(0, -1));
        var atEnd = panel.SelectedValue;
        panel.SelectedValue = panel.MinimumValue;
        f.Window.MouseWheel(point, new Vector(0, 1));
        f.Window.UpdateLayout();

        // Assert
        last.Should().Be(panel.MaximumValue);
        atEnd.Should().Be(panel.MaximumValue);
        panel.SelectedValue.Should().Be(panel.MinimumValue);
    }

    [AvaloniaFact]
    public async Task Columns_MatchExistingPickerStyles()
    {
        // Arrange
        await using var f = new LayoutFixture();
        f.Window.Styles.Add(new Style(selector => selector.OfType<DateTimePickerPanel>())
        {
            Setters = { new Setter(Panel.BackgroundProperty, Brushes.Coral) }
        });

        // Act
        var picker = Arrange(f, true, DateTimePickerPanelType.Month);

        // Assert
        picker.Background.Should().BeSameAs(Brushes.Coral);
    }

    private static DateTimePickerPanel Arrange(LayoutFixture f, bool date, DateTimePickerPanelType type)
    {
        Control picker = date
            ? new DatePickerPresenter { Date = new DateTimeOffset(2026, 4, 12, 0, 0, 0, TimeSpan.Zero) }
            : new TimePickerPresenter
                { ClockIdentifier = "12HourClock", UseSeconds = true, Time = new TimeSpan(4, 15, 20) };
        f.Window.Content = picker;
        f.Window.Width = 380;
        f.Resize(380);
        var panel = picker.GetVisualDescendants().OfType<DateTimePickerPanel>().Single(v => v.PanelType == type);
        foreach (var viewer in panel.GetVisualAncestors().OfType<ScrollViewer>())
        {
            viewer.IsScrollInertiaEnabled = false;
        }

        AvaloniaHeadlessPlatform.ForceRenderTimerTick(3);
        return panel;
    }
}

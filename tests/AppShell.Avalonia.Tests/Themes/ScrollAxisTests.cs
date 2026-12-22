namespace AppShell.Avalonia.Tests.Themes;

using AwesomeAssertions;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Headless;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Media;
using global::AppShell.Avalonia.Tests.Controls.Layouts;
using global::AppShell.Avalonia.Tests.Platform;

public sealed class ScrollAxisTests
{
    [AvaloniaTheory]
    [InlineData(true, false)]
    [InlineData(false, false)]
    [InlineData(true, true)]
    [InlineData(false, true)]
    public async Task DiagonalDrag_OversizedChild_MovesOnlyTheEnabledAxis(bool horizontal, bool pen)
    {
        // Arrange
        await using var f = new LayoutFixture();
        var viewer = new ScrollViewer
        {
            Content = new Border { Width = 1400, Height = 1400, Background = Brushes.Blue },
            HorizontalScrollBarVisibility = horizontal ? ScrollBarVisibility.Auto : ScrollBarVisibility.Disabled,
            VerticalScrollBarVisibility = horizontal ? ScrollBarVisibility.Disabled : ScrollBarVisibility.Auto,
            IsScrollInertiaEnabled = false
        };
        f.Window.Content = viewer;
        f.Window.Width = 400;
        f.Resize(400);
        var start = new Point(180, 160);
        var delta = new Vector(-80, -80);

        // Act
        if (pen)
        {
            PenInput.Drag(f.Window, start, delta);
        }
        else
        {
            using var finger = f.Window.TouchBegin(start);
            f.Window.TouchMove(finger, start + delta);
            f.Window.TouchEnd(finger, start + delta);
        }

        f.Window.UpdateLayout();

        // Assert
        (horizontal ? viewer.Offset.X : viewer.Offset.Y).Should().BePositive();
        (horizontal ? viewer.Offset.Y : viewer.Offset.X).Should().Be(0);
    }

    [AvaloniaFact]
    public async Task HiddenBars_KeepBothAxesEnabled()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var viewer = new ScrollViewer
        {
            Content = new Border { Width = 1400, Height = 1400, Background = Brushes.Blue },
            HorizontalScrollBarVisibility = ScrollBarVisibility.Hidden,
            VerticalScrollBarVisibility = ScrollBarVisibility.Hidden,
            IsScrollInertiaEnabled = false
        };
        f.Window.Content = viewer;
        f.Window.Width = 400;
        f.Resize(400);

        // Act
        PenInput.Drag(f.Window, new Point(180, 160), new Vector(-80, -80));

        // Assert
        viewer.Offset.X.Should().BePositive();
        viewer.Offset.Y.Should().BePositive();
    }
}

namespace AppShell.Avalonia.Tests.Controls.Layouts;

using AwesomeAssertions;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Headless;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Interactivity;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Controls.Sections;
using global::AppShell.Avalonia.Tests.Platform;

public sealed class NavigationDrawerScrollTests
{
    [AvaloniaTheory]
    [InlineData(Dock.Top, false)]
    [InlineData(Dock.Bottom, false)]
    [InlineData(Dock.Top, true)]
    [InlineData(Dock.Bottom, true)]
    public async Task MenuAtLimit_SecondFlickKeepsMenuAndSelection(Dock placement, bool pen)
    {
        // Arrange
        await using var f = new LayoutFixture();
        f.Shell.Resources["AppShell.TopDrawerSlideDuration"] = TimeSpan.Zero;
        for (var i = 1; i <= 27; i++)
        {
            f.Shell.Items.Add(new ShellSection
                { Id = $"section{i}", Header = $"Section {i}", Content = new ContentPage() });
        }

        f.Shell.NavigationLayouts.Add(new NavigationLayout { Menu = NavigationMenu.Drawer, Placement = placement });
        f.Resize(700);
        var toggle = f.Shell.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "PART_NavigationToggle");
        toggle.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        f.Resize(700);
        var drawer = f.Shell.GetVisualDescendants().OfType<DrawerPage>().Single();
        var scroll = f.Shell.GetVisualDescendants().OfType<ScrollViewer>()
            .Single(v => v.Name == "PART_NavigationScroll");
        scroll.IsScrollInertiaEnabled = false;
        var top = placement == Dock.Top;
        scroll.Offset = top ? scroll.ScrollBarMaximum : default;
        f.Resize(700);
        var original = scroll.Offset;
        var point = scroll.TranslatePoint(new Rect(scroll.Bounds.Size).Center, f.Window)!.Value;
        var drag = new Vector(0, top ? -80 : 80);
        AvaloniaHeadlessPlatform.ForceRenderTimerTick(3);

        // Act
        if (pen)
        {
            PenInput.Drag(f.Window, point, drag);
        }
        else
        {
            using var finger = f.Window.TouchBegin(point);
            f.Window.TouchMove(finger, point + drag);
            f.Window.TouchEnd(finger, point + drag);
        }

        f.Resize(700);

        // Assert
        scroll.Extent.Height.Should().BeGreaterThan(scroll.Viewport.Height);
        drawer.IsOpen.Should().BeTrue();
        scroll.Offset.Should().Be(original);
        f.Shell.SelectedSection.Should().BeSameAs(f.Main);
    }
}

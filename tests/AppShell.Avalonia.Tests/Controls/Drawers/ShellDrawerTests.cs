namespace AppShell.Avalonia.Tests.Controls.Drawers;

using AwesomeAssertions;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Interactivity;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Tests.Controls.Layouts;

public sealed class ShellDrawerTests
{
    private static readonly TimeSpan _timeout = TimeSpan.FromSeconds(5);

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task AllEdges_OpenTogether_PreserveContentAndPageOnResize(bool adaptive)
    {
        // Arrange
        await using var f = new LayoutFixture();
        f.Shell.IsAdaptive = adaptive;
        f.Shell.Resources["AppShell.TopDrawerSlideDuration"] = TimeSpan.Zero;
        if (adaptive)
        {
            f.Shell.NavigationLayouts.Add(new NavigationLayout());
            f.Shell.NavigationLayouts.Add(new NavigationLayout
                { MinWidth = 680, Menu = NavigationMenu.Sidebar, Placement = Dock.Left });
        }

        var drawers = f.Shell.Drawers;
        foreach (var edge in Enum.GetValues<DrawerPlacement>())
        {
            drawers.Add(new DrawerPage
            {
                DrawerPlacement = edge, DrawerLength = 100 + drawers.Count * 5,
                Drawer = new Border { Child = new TextBox { Text = edge.ToString() } }
            });
        }

        f.Resize(780);
        // Measure the final extents without relying on the desktop animation clock.
        foreach (var panel in drawers.SelectMany(d => d.GetVisualDescendants().OfType<Panel>()))
        {
            panel.Transitions = null;
        }

        var page = f.Main.CurrentPage!;
        var detached = 0;
        page.DetachedFromVisualTree += (_, _) => detached++;

        // Act
        foreach (var drawer in drawers)
        {
            drawer.IsOpen = true;
        }

        f.Resize(480);
        f.Resize(860);

        // Assert
        drawers.Should().OnlyContain(p => p.IsOpen);
        foreach (var drawer in drawers)
        {
            var view = (Border)drawer.Drawer!;
            view.IsAttachedToVisualTree().Should().BeTrue();
            view.Child.Should().BeOfType<TextBox>().Which.Text.Should().Be(drawer.DrawerPlacement.ToString());
            var point = view.TranslatePoint(default, f.Shell)!.Value;
            var bounds = f.Shell.Bounds;
            var gap = drawer.DrawerPlacement switch
            {
                DrawerPlacement.Left => point.X,
                DrawerPlacement.Right => bounds.Width - view.Bounds.Width - point.X,
                DrawerPlacement.Top => point.Y,
                _ => bounds.Height - view.Bounds.Height - point.Y
            };
            gap.Should().BeApproximately(0, 1);
            var extent = drawer.DrawerPlacement is DrawerPlacement.Left or DrawerPlacement.Right
                ? view.Bounds.Width
                : view.Bounds.Height;
            extent.Should().BeApproximately(drawer.DrawerLength, 1);
        }

        f.Main.CurrentPage.Should().BeSameAs(page);
        detached.Should().Be(0);
        f.Shell.Items.Count.Should().Be(2);
    }

    [AvaloniaFact]
    public async Task Back_ClosesInOpeningOrderBeforePoppingTheStack()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var left = new DrawerPage { DrawerPlacement = DrawerPlacement.Left, Drawer = "left" };
        var right = new DrawerPage { DrawerPlacement = DrawerPlacement.Right, Drawer = "right" };
        f.Shell.Drawers.Add(left);
        f.Shell.Drawers.Add(right);
        f.Resize(800);
        var nav = f.Session.Navigation;
        await nav.PushAsync(new ShellPageRequest("detail")).WaitAsync(_timeout);
        right.IsOpen = true;
        left.IsOpen = true;
        f.Resize(800);

        // Act
        var back = new RoutedEventArgs(TopLevel.BackRequestedEvent);
        f.Window.RaiseEvent(back);
        f.Resize(800);

        // Assert
        back.Handled.Should().BeTrue();
        left.IsOpen.Should().BeFalse();
        right.IsOpen.Should().BeTrue();
        f.Main.StackDepth.Should().Be(2);
        (await nav.GoBackAsync().WaitAsync(_timeout)).Should().Be(NavigationResult.Completed);
        right.IsOpen.Should().BeFalse();
        f.Main.StackDepth.Should().Be(2);
        (await nav.GoBackAsync().WaitAsync(_timeout)).Should().Be(NavigationResult.Completed);
        f.Main.StackDepth.Should().Be(1);
    }

    [AvaloniaFact]
    public async Task Back_CancelledClosing_PreservesOtherDrawersAndCurrentPage()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var first = new DrawerPage { Drawer = "left", IsOpen = true };
        var draft = new DrawerPage { Drawer = "draft", DrawerPlacement = DrawerPlacement.Right, IsOpen = true };
        var attempts = 0;
        draft.Closing += (_, e) =>
        {
            attempts++;
            e.Cancel = true;
        };
        f.Shell.Drawers.Add(first);
        f.Shell.Drawers.Add(draft);
        f.Resize(900);

        // Act
        var result = await f.Session.Navigation.GoBackAsync().WaitAsync(_timeout);

        // Assert
        result.Should().Be(NavigationResult.Rejected);
        attempts.Should().Be(1);
        first.IsOpen.Should().BeTrue();
        draft.IsOpen.Should().BeTrue();
        f.Main.StackDepth.Should().Be(1);
    }

    [AvaloniaFact]
    public async Task OpenDrawer_UpdatesBackAndRemovalReleasesIt()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var drawer = new DrawerPage { Drawer = "tools" };
        f.Resize(640);
        f.Shell.Drawers.Add(drawer);
        f.Resize(640);
        var nav = f.Session.Navigation;

        // Act
        drawer.IsOpen = true;
        f.Resize(640);
        var canGoBack = nav.CanGoBack;
        f.Shell.Drawers.Clear();
        f.Resize(640);

        // Assert
        canGoBack.Should().BeTrue();
        nav.CanGoBack.Should().BeFalse();
        drawer.Parent.Should().BeNull();
        drawer.IsAttachedToVisualTree().Should().BeFalse();
        drawer.IsOpen = false;
        drawer.IsOpen = true;
        nav.CanGoBack.Should().BeFalse();
    }
}

namespace AppShell.Avalonia.Tests.Controls.Drawers;

using AwesomeAssertions;
using global::Avalonia.Animation;
using global::Avalonia.Animation.Easings;
using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Layout;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Tests.Controls.Layouts;

public sealed class DrawerResourceTests
{
    [AvaloniaFact]
    public async Task NestedResource_OverridesWindowAndFallsBackAfterRemoval()
    {
        await using var a = new LayoutFixture();
        await using var b = new LayoutFixture();
        var transition = new PendingDrawerTransition();
        var shared = new PendingDrawerTransition();
        a.Window.Resources["AppShell.Motion.DrawerTransition"] = shared;
        a.Shell.Resources["AppShell.Motion.DrawerTransition"] = transition;
        b.Window.Resources["AppShell.Motion.Enabled"] = false;
        var first = new DrawerPage { Drawer = new Border(), DrawerPlacement = DrawerPlacement.Left };
        var second = new DrawerPage { Drawer = new Border(), DrawerPlacement = DrawerPlacement.Top };
        a.Shell.Drawers.Add(first);
        b.Shell.Drawers.Add(second);
        a.Resize(820);
        b.Resize(820);

        first.IsOpen = true;
        second.IsOpen = true;
        a.Resize(820);
        b.Resize(820);
        transition.Calls.Should().ContainSingle();
        shared.Calls.Should().BeEmpty();
        second.GetVisualDescendants().OfType<Panel>().Single(v => v.Name == "PART_PaneRoot")
            .RenderTransform.Should().BeNull();

        a.Shell.Resources.Remove("AppShell.Motion.DrawerTransition");
        first.IsOpen = false;
        shared.Calls.Should().ContainSingle();
        transition.Calls.Single().Token.IsCancellationRequested.Should().BeTrue();
        transition.Calls.Single().Completion.SetResult();
        shared.Calls.Single().Completion.SetResult();
    }

    [AvaloniaFact]
    public async Task DisableDuringExit_CancelsAndRestoresLocalTransition()
    {
        await using var f = new LayoutFixture();
        var local = new PendingDrawerTransition();
        var shared = new PendingDrawerTransition();
        f.Shell.Resources["AppShell.Motion.DrawerTransition"] = shared;
        var drawer = new DrawerPage { Drawer = new Border(), DrawerPlacement = DrawerPlacement.Left };
        Drawer.SetTransition(drawer, local);
        f.Shell.Drawers.Add(drawer);
        f.Resize(820);
        drawer.IsOpen = true;
        f.Resize(820);
        drawer.IsOpen = false;
        local.Calls.Should().HaveCount(2);

        f.Shell.Resources["AppShell.Motion.Enabled"] = false;

        local.Calls[1].Token.IsCancellationRequested.Should().BeTrue();
        drawer.IsOpen = true;
        f.Resize(820);
        local.Calls.Should().HaveCount(2);
        f.Shell.Resources.Remove("AppShell.Motion.Enabled");
        drawer.IsOpen = false;
        local.Calls.Should().HaveCount(3);
        shared.Calls.Should().BeEmpty();
        Drawer.SetTransition(drawer, null);
        drawer.IsOpen = true;
        f.Resize(820);
        shared.Calls.Should().ContainSingle();
        foreach (var call in local.Calls.Concat(shared.Calls))
        {
            call.Completion.SetResult();
        }
    }

    [AvaloniaFact]
    public async Task Rail_UpdatesPaneAndReserveTogetherAndStopsMidExpansion()
    {
        await using var f = new LayoutFixture();
        f.Shell.NavigationLayouts.Add(new NavigationLayout
        {
            Menu = NavigationMenu.Rail, Placement = Dock.Left, ShowExpandButton = true,
            Width = 72, ExpandedWidth = 232, ExpansionMode = SplitViewDisplayMode.Inline
        });
        f.Resize(960);
        var split = f.Shell.GetVisualDescendants().OfType<SplitView>().Single(s => s.Name == "PART_NavigationRail");
        var parts = split.GetVisualDescendants().OfType<Control>()
            .Where(c => c.TemplatedParent == split && c.Name is "Reserve" or "PART_PaneRoot").ToArray();
        var easing = new LinearEasing();
        var duration = TimeSpan.FromSeconds(10);
        f.Shell.Resources["AppShell.Motion.Duration"] = duration;
        f.Shell.Resources["AppShell.Motion.Easing"] = easing;
        f.Shell.IsRailExpanded = true;
        f.Resize(960);

        parts.Should().HaveCount(2);
        foreach (var part in parts)
        {
            var transition = part.Transitions!.OfType<DoubleTransition>().Single();
            transition.Duration.Should().Be(duration);
            transition.Easing.Should().BeSameAs(easing);
        }

        f.Shell.Resources["AppShell.Motion.Enabled"] = false;
        f.Resize(960);
        foreach (var part in parts)
        {
            part.IsAnimating(Layoutable.WidthProperty).Should().BeFalse();
            part.Bounds.Width.Should().Be(232);
        }

        f.Shell.Resources.Remove("AppShell.Motion.Enabled");
        f.Shell.Resources.Remove("AppShell.Motion.Duration");
        foreach (var part in parts)
        {
            part.Transitions!.OfType<DoubleTransition>().Single().Duration.Should().Be(TimeSpan.FromMilliseconds(180));
        }
    }
}

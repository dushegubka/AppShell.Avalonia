namespace AppShell.Avalonia.Tests.Controls.Drawers;

using AwesomeAssertions;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Media;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Tests.Controls.Layouts;

public sealed class DrawerTransitionTests
{
    [AvaloniaTheory]
    [InlineData(DrawerPlacement.Top)]
    [InlineData(DrawerPlacement.Bottom)]
    [InlineData(DrawerPlacement.Left)]
    [InlineData(DrawerPlacement.Right)]
    public async Task Close_KeepsOnlyThePanelAtFullSizeUntilExitCompletes(DrawerPlacement edge)
    {
        // Arrange
        await using var f = new LayoutFixture();
        var motion = new PendingDrawerTransition();
        var body = new Border { RenderTransform = new TranslateTransform(0, 7), Opacity = 0.8 };
        var drawer = new DrawerPage { Drawer = body, DrawerLength = 100, DrawerPlacement = edge };
        Drawer.SetTransition(drawer, motion);
        f.Shell.Drawers.Add(drawer);
        f.Resize(840);
        drawer.IsOpen = true;
        f.Resize(840);
        var enter = motion.Calls.Single();
        enter.Completion.SetResult();
        f.Resize(840);

        // Act
        drawer.IsOpen = false;
        f.Resize(840);
        var exit = motion.Calls.Last();
        var size = body.Bounds.Size;
        var visible = body.IsEffectivelyVisible;
        var canGoBack = f.Session.Navigation.CanGoBack;
        exit.Completion.SetResult();
        f.Resize(840);

        // Assert
        motion.Calls.Should().HaveCount(2);
        enter.Forward.Should().BeTrue();
        enter.From.Should().BeNull();
        enter.To.Should().NotBeNull().And.NotBeSameAs(body);
        exit.From.Should().BeSameAs(enter.To);
        exit.To.Should().BeNull();
        exit.Forward.Should().BeFalse();
        visible.Should().BeTrue();
        (edge is DrawerPlacement.Top or DrawerPlacement.Bottom ? size.Height : size.Width).Should().Be(100);
        canGoBack.Should().BeFalse();
        body.IsEffectivelyVisible.Should().BeFalse();
        body.Opacity.Should().Be(0.8);
        body.RenderTransform.Should().BeOfType<TranslateTransform>().Which.Y.Should().Be(7);
    }

    [AvaloniaFact]
    public async Task Reopen_CancelsPreviousRunsAndIgnoresTheirLateCompletion()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var motion = new PendingDrawerTransition();
        var body = new TextBox { Text = "draft" };
        var drawer = new DrawerPage { Drawer = body, DrawerLength = 98, DrawerPlacement = DrawerPlacement.Top };
        Drawer.SetTransition(drawer, motion);
        f.Shell.Drawers.Add(drawer);
        f.Resize(820);

        // Act
        drawer.IsOpen = true;
        f.Resize(820);
        drawer.IsOpen = false;
        f.Resize(820);
        drawer.IsOpen = true;
        f.Resize(820);
        motion.Calls[1].Completion.SetResult();
        motion.Calls[0].Completion.SetResult();
        f.Resize(820);
        var active = motion.Calls.Last();
        active.Completion.SetResult();
        f.Resize(820);

        // Assert
        motion.Calls.Select(call => call.Forward).Should().Equal(true, false, true);
        motion.Calls.Select(call => call.Token.IsCancellationRequested).Should().Equal(true, true, false);
        body.IsEffectivelyVisible.Should().BeTrue();
        body.Bounds.Height.Should().Be(98);
        body.TranslatePoint(default, drawer)!.Value.Y.Should().Be(0);
        body.Text.Should().Be("draft");
    }

    [AvaloniaFact]
    public async Task ClosingVeto_DoesNotStartExitOrCancelEnter_DetachCancelsIt()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var motion = new PendingDrawerTransition();
        var drawer = new DrawerPage { Drawer = new Border() };
        Drawer.SetTransition(drawer, motion);
        f.Shell.Drawers.Add(drawer);
        f.Resize(820);
        drawer.IsOpen = true;
        f.Resize(820);
        drawer.Closing += (_, e) => e.Cancel = true;

        // Act
        drawer.IsOpen = false;
        f.Resize(820);
        var enter = motion.Calls.Single();
        var canceledByVeto = enter.Token.IsCancellationRequested;
        f.Shell.Drawers.Remove(drawer);
        enter.Completion.SetResult();
        f.Resize(820);

        // Assert
        canceledByVeto.Should().BeFalse();
        enter.Token.IsCancellationRequested.Should().BeTrue();
        motion.Calls.Should().ContainSingle();
        drawer.IsAttachedToVisualTree().Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task Layout_OverridesBoundTransitionAndRestoresLatestValueWithoutReplaying()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var source = new DrawerPage();
        var local = new PendingDrawerTransition();
        var wide = new PendingDrawerTransition();
        var drawer = new DrawerPage { Drawer = new Border() };
        using var binding = drawer.Bind(Drawer.TransitionProperty, source.GetObservable(Drawer.TransitionProperty));
        var layouts = Drawer.GetLayouts(drawer);
        layouts.Add(new DrawerLayout { MinWidth = 720, Transition = wide });
        f.Shell.Drawers.Add(drawer);
        f.Resize(720);

        // Act
        Drawer.SetTransition(source, local);
        drawer.IsOpen = true;
        f.Resize(720);
        var selected = Drawer.GetTransition(drawer);
        wide.Calls.Single().Completion.SetResult();
        f.Resize(719);
        var restored = Drawer.GetTransition(drawer);
        f.Resize(720);
        layouts.Clear();
        drawer.IsOpen = false;
        f.Resize(720);
        local.Calls.Single().Completion.SetResult();

        // Assert
        selected.Should().BeSameAs(wide);
        restored.Should().BeSameAs(local);
        Drawer.GetTransition(drawer).Should().BeSameAs(local);
        wide.Calls.Single().Forward.Should().BeTrue();
        local.Calls.Single().Forward.Should().BeFalse();
    }
}

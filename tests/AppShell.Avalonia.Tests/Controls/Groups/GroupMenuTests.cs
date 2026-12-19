namespace AppShell.Avalonia.Tests.Controls.Groups;

using AwesomeAssertions;
using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Interactivity;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Controls.Sections;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Tests.Controls.Layouts;

public sealed class GroupMenuTests
{
    [AvaloniaFact]
    public async Task Inline_ExpandingDoesNotSelect_AndCollapsedChildrenAreLazy()
    {
        // Arrange
        await using var f = new LayoutFixture();
        f.Shell.NavigationMenu = NavigationMenu.Sidebar;
        f.Other.Group = new SectionGroup { Header = "Sales" };
        f.Resize(970);
        var sales = f.Shell.NavigationTree.Last();
        var children = Buttons(f.Shell).Count();

        // Act
        Click(Find(f.Shell, sales));
        f.Resize(970);
        var selection = f.Shell.ActiveItem;
        Click(Find(f.Shell, sales.Children.Single()));
        f.Resize(970);

        // Assert
        children.Should().Be(2);
        selection.Should().BeSameAs(f.Main);
        f.Shell.ActiveItem.Should().BeSameAs(f.Other);
        sales.IsExpanded.Should().BeTrue();
        sales.IsActive.Should().BeTrue();
        f.Shell.NavigationItems.Should().HaveCount(2);
    }

    [AvaloniaTheory]
    [InlineData(NavigationMenu.Bar)]
    [InlineData(NavigationMenu.Rail)]
    [InlineData(NavigationMenu.Tabs)]
    public async Task CompactMenu_UsesTheGroupAsAnchor_AndBackDoesNotPopPages(NavigationMenu menu)
    {
        // Arrange
        await using var f = new LayoutFixture();
        f.Shell.NavigationMenu = menu;
        f.Shell.TabStripPlacement = menu == NavigationMenu.Rail ? Dock.Left : Dock.Bottom;
        f.Other.Group = new SectionGroup { Header = "Sales" };
        f.Resize(730);
        var anchor = Find(f.Shell, f.Shell.NavigationTree.Last());

        // Act
        Click(anchor);
        f.Resize(730);
        var popup = (Flyout)FlyoutBase.GetAttachedFlyout(anchor)!;
        var open = popup.IsOpen;
        var tree = ((Control)popup.Content!).GetVisualDescendants().OfType<TreeView>().Any();
        var back = await f.Session.Navigation.GoBackAsync().WaitAsync(TimeSpan.FromSeconds(2));

        // Assert
        open.Should().BeTrue();
        tree.Should().Be(menu != NavigationMenu.Bar);
        back.Should().Be(NavigationResult.Completed);
        popup.IsOpen.Should().BeFalse();
        f.Shell.SelectedSection.Should().BeSameAs(f.Main);
    }

    [AvaloniaFact]
    public async Task DrillDown_BackMovesOneLevelAtATime_GuardVetoKeepsTheCurrentLevel()
    {
        // Arrange
        await using var f = new LayoutFixture();
        f.Shell.NavigationMenu = NavigationMenu.Bar;
        f.Other.Group = new SectionGroup { Header = "Reports", Parent = new SectionGroup { Header = "Sales" } };
        f.Resize(780);
        var called = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await f.Session.Navigation.PushAsync(new ShellPageContent("draft", CanLeaveAsync: _ =>
        {
            called.TrySetResult();
            return ValueTask.FromResult(false);
        })).WaitAsync(TimeSpan.FromSeconds(2));
        var sales = f.Shell.NavigationTree.Last();
        var reports = sales.Children.Single();
        var anchor = Find(f.Shell, sales);
        Click(anchor);
        f.Resize(780);
        var flyout = (Flyout)FlyoutBase.GetAttachedFlyout(anchor)!;

        // Act
        Click(Find((Control)flyout.Content!, reports));
        f.Resize(780);
        Click(Find((Control)flyout.Content!, reports.Children.Single()));
        await called.Task.WaitAsync(TimeSpan.FromSeconds(2));
        f.Resize(780);
        var vetoed = flyout.IsOpen && !sales.IsActive;
        await f.Session.Navigation.GoBackAsync().WaitAsync(TimeSpan.FromSeconds(2));
        f.Resize(780);
        var returned = flyout.IsOpen && Find((Control)flyout.Content!, reports).IsEffectivelyVisible;
        await f.Session.Navigation.GoBackAsync().WaitAsync(TimeSpan.FromSeconds(2));

        // Assert
        vetoed.Should().BeTrue();
        returned.Should().BeTrue();
        flyout.IsOpen.Should().BeFalse();
        f.Shell.ActiveItem.Should().BeSameAs(f.Main);
        f.Main.StackDepth.Should().Be(2);
    }

    private static IEnumerable<Button> Buttons(Control host) => host.GetVisualDescendants().OfType<Button>()
        .Where(b => b.IsEffectivelyVisible && b.DataContext is NavigationNode);

    private static Button Find(Control host, NavigationNode node) =>
        Buttons(host).Single(b => ReferenceEquals(b.DataContext, node));

    private static void Click(Button button) => button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
}

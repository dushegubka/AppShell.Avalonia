namespace AppShell.Avalonia.Tests.Controls.Groups;

using AwesomeAssertions;
using global::Avalonia.Controls;
using global::Avalonia.Automation;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Interactivity;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Controls.Sections;
using global::AppShell.Avalonia.Tests.Controls.Layouts;

public sealed class GroupFocusTests
{
    [AvaloniaFact]
    public async Task Drawer_FocusesCommittedLeafAndPreservesApplicationAccessibilityName()
    {
        // Arrange
        await using var f = new LayoutFixture();
        f.Main.Group = new SectionGroup { Header = "Sales" };
        AutomationProperties.SetName(f.Main, "Today's orders");
        f.Shell.NavigationMenu = NavigationMenu.Drawer;
        f.Resize(520);
        var toggle = f.Shell.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "PART_NavigationToggle");

        // Act
        Click(toggle);
        f.Resize(520);
        var leaf = Row(f.Shell, f.Shell.NavigationTree.First().Children.Single());

        // Assert
        f.Window.FocusManager.GetFocusedElement().Should().BeSameAs(leaf);
        AutomationProperties.GetName(leaf).Should().Be("Today's orders");
        AutomationProperties.GetItemStatus(leaf).Should().NotBeNullOrEmpty();
    }

    [AvaloniaFact]
    public async Task More_ResizingAcrossAnOverflowBoundary_ClosesStalePopupAndKeepsLocalizedLabel()
    {
        // Arrange
        await using var f = new LayoutFixture();
        f.Shell.Resources["AppShell.NavigationOverflowLabel"] = "Другие";
        f.Shell.NavigationMenu = NavigationMenu.Bar;
        f.Shell.TabStripPlacement = Dock.Bottom;
        f.Other.Group = new SectionGroup { Header = "Very long additional destinations" };
        f.Shell.Items.Add(new ShellSection { Header = "Another destination", Content = new ContentPage() });
        f.Resize(112);
        var more = f.Shell.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "PART_OverflowButton");
        Click(more);
        f.Resize(112);
        var popup = (Flyout)FlyoutBase.GetAttachedFlyout(more)!;

        // Act
        f.Resize(240);

        // Assert
        more.IsVisible.Should().BeTrue();
        popup.IsOpen.Should().BeFalse();
        more.Content.Should().Be("Другие");
        f.Shell.ShellNavigation.CanGoBack.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task DrillDown_BackRestoresTheBranchThatOpenedTheNestedLevel()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var root = new SectionGroup { Header = "Favorites" };
        f.Other.Group = new SectionGroup { Header = "First", Parent = root };
        f.Shell.Items.Add(new ShellSection
        {
            Header = "Detail", Content = new ContentPage(),
            Group = new SectionGroup { Header = "Second", Parent = root }
        });
        f.Shell.NavigationMenu = NavigationMenu.Bar;
        f.Resize(480);
        var group = f.Shell.NavigationTree.Last();
        var anchor = Row(f.Shell, group);
        Click(anchor);
        f.Resize(480);
        var popup = (Flyout)FlyoutBase.GetAttachedFlyout(anchor)!;
        var branch = group.Children.Last();
        Click(Row((Control)popup.Content!, branch));
        f.Resize(480);

        // Act
        await f.Session.Navigation.GoBackAsync().WaitAsync(TimeSpan.FromSeconds(2));
        f.Resize(480);
        var row = Row((Control)popup.Content!, branch);

        // Assert
        row.IsFocused.Should().BeTrue();
        var back = ((Control)popup.Content!).GetVisualDescendants().OfType<Button>()
            .Single(button => button.Name == "PART_GroupBack");
        AutomationProperties.GetName(back).Should().Contain("Back");
    }

    private static Button Row(Control host, NavigationNode node) => host.GetVisualDescendants().OfType<Button>()
        .Single(button => ReferenceEquals(button.DataContext, node));

    private static void Click(Button button) => button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
}

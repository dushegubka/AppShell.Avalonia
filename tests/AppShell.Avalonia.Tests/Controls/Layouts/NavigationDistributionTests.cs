namespace AppShell.Avalonia.Tests.Controls.Layouts;

using AwesomeAssertions;
using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Controls.Sections;

public sealed class NavigationDistributionTests
{
    [AvaloniaTheory]
    [InlineData(NavigationDistribution.Auto)]
    [InlineData(NavigationDistribution.Compact)]
    [InlineData(NavigationDistribution.Equal)]
    [InlineData(NavigationDistribution.SpaceBetween)]
    [InlineData(NavigationDistribution.SpaceAround)]
    public async Task HorizontalMenu_DistributesFreeSpaceAndPreservesStack(NavigationDistribution mode)
    {
        // Arrange
        await using var f = new LayoutFixture();
        f.Other.Header = "A much longer section";
        f.Shell.NavigationLayouts.Add(new NavigationLayout
        {
            Menu = NavigationMenu.Bar, Distribution = mode, Spacing = 8, Padding = new global::Avalonia.Thickness()
        });
        f.Resize(700);
        var page = f.Main.CurrentPage!;
        var first = f.Shell.ContainerFromIndex(0)!;
        var last = f.Shell.ContainerFromIndex(1)!;

        // Act
        f.Resize(800);
        var gap = last.Bounds.X - first.Bounds.Right;

        // Assert
        f.Main.CurrentPage.Should().BeSameAs(page);
        var width = f.Shell.ItemsPanelRoot!.Bounds.Width;
        switch (mode)
        {
            case NavigationDistribution.Equal:
                first.Bounds.Width.Should().BeApproximately((width - 8) / 2, 1);
                last.Bounds.Width.Should().BeApproximately(first.Bounds.Width, 1);
                gap.Should().BeApproximately(8, 1);
                break;
            case NavigationDistribution.SpaceAround:
                first.Bounds.Left.Should().BeGreaterThan(0);
                (width - last.Bounds.Right).Should().BeApproximately(first.Bounds.Left, 1);
                gap.Should().BeApproximately(8 + 2 * first.Bounds.Left, 2);
                break;
            case NavigationDistribution.SpaceBetween:
                first.Bounds.Left.Should().Be(0);
                last.Bounds.Right.Should().BeApproximately(width, 1);
                gap.Should().BeGreaterThan(8);
                break;
            default:
                gap.Should().BeApproximately(8, 1);
                first.Bounds.Left.Should().Be(0);
                last.Bounds.Right.Should().BeLessThan(width);
                break;
        }
    }

    [AvaloniaFact]
    public async Task Equal_GroupedOverflow_PreservesSelectionOnReturnToWideLayout()
    {
        // Arrange
        await using var f = new LayoutFixture();
        f.Other.Group = new SectionGroup { Header = "A long heading that should not fit" };
        f.Shell.NavigationLayouts.Add(new NavigationLayout
        {
            Menu = NavigationMenu.Bar, Distribution = NavigationDistribution.Equal
        });
        f.Resize(230);
        var more = f.Shell.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "PART_OverflowButton");

        // Act
        f.Shell.SelectItemCommand.Execute(f.Other);
        f.Resize(230);
        var selected = more.IsVisible && more.Classes.Contains("active-section");
        f.Resize(1280);

        // Assert
        selected.Should().BeTrue();
        more.IsVisible.Should().BeFalse();
        f.Shell.SelectedSection.Should().BeSameAs(f.Other);
        f.Shell.NavigationTree.Last().IsActive.Should().BeTrue();
    }

    [AvaloniaFact]
    public async Task Equal_StandaloneSelector_UpdatesAfterReplacingTheRuleAndIgnoresHiddenItems()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var menu = new ShellNavigationView { Width = 600 };
        menu.Items.Add(new TabItem { Header = "One" });
        menu.Items.Add(new TabItem { Header = "Hidden", IsVisible = false });
        menu.Items.Add(new TabItem { Header = "Two" });
        menu.NavigationLayouts.Add(new NavigationLayout());
        f.Shell.Header = menu;
        f.Resize(760);
        var original = menu.ContainerFromIndex(0)!.Bounds.Width;

        // Act
        menu.NavigationLayouts[0] = new NavigationLayout { Distribution = NavigationDistribution.Equal };
        f.Resize(760);

        // Assert
        var item = menu.ContainerFromIndex(0)!;
        item.Bounds.Width.Should().BeGreaterThan(original);
        item.Bounds.Width.Should().BeApproximately(menu.ItemsPanelRoot!.Bounds.Width / 2, 1);
        menu.ContainerFromIndex(2)!.Bounds.Width.Should().BeApproximately(item.Bounds.Width, 1);
    }

    [AvaloniaFact]
    public async Task Auto_WidthFitsOneTabAndMore_RetainsExistingOverflowThreshold()
    {
        // Arrange
        await using var f = new LayoutFixture();
        f.Other.Header = new Border { Width = 450 };
        f.Shell.NavigationLayouts.Add(new NavigationLayout
        {
            Menu = NavigationMenu.Bar, Spacing = 20, Padding = new global::Avalonia.Thickness()
        });
        f.Resize(110);
        var first = f.Shell.ContainerFromIndex(0)!;
        var more = f.Shell.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "PART_OverflowButton");
        var threshold = first.DesiredSize.Width + more.DesiredSize.Width;

        // Act
        f.Resize(threshold + 1);

        // Assert
        first.Focusable.Should().BeTrue();
        ((MenuFlyout)more.Flyout!).Items.Should().ContainSingle();
        f.Resize(threshold - 1);
        first.Focusable.Should().BeFalse();
        ((MenuFlyout)more.Flyout!).Items.Should().HaveCount(2);
    }

    [AvaloniaFact]
    public async Task Compact_WhenItemsOverflow_KeepsMoreNextToLastVisibleTab()
    {
        // Arrange
        await using var f = new LayoutFixture();
        f.Shell.NavigationLayouts.Add(new NavigationLayout
        {
            Menu = NavigationMenu.Bar, Distribution = NavigationDistribution.Compact, Spacing = 8
        });
        f.Shell.Items.Add(new ShellSection { Header = new Border { Width = 340 }, Content = new ContentPage() });

        // Act
        f.Resize(395);

        // Assert
        var more = f.Shell.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "PART_OverflowButton");
        more.IsVisible.Should().BeTrue();
        more.Bounds.Left.Should().BeApproximately(f.Shell.ContainerFromIndex(1)!.Bounds.Right + 8, 1);
    }

    [AvaloniaFact]
    public async Task Equal_WhenLongestItemDoesNotFit_KeepsOverflowAndFocusTargets()
    {
        // Arrange
        await using var f = new LayoutFixture();
        f.Shell.NavigationLayouts.Add(new NavigationLayout
        {
            Menu = NavigationMenu.Bar, Distribution = NavigationDistribution.Equal, Spacing = 8
        });
        f.Shell.Items.Add(new ShellSection { Header = new Border { Width = 220 }, Content = new ContentPage() });
        f.Resize(940);
        var more = f.Shell.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "PART_OverflowButton");
        var last = f.Shell.ContainerFromIndex(2)!;

        // Act
        f.Resize(460);

        // Assert
        more.IsVisible.Should().BeTrue();
        last.Focusable.Should().BeFalse();
        ((MenuFlyout)more.Flyout!).Items.Should().ContainSingle();
        f.Shell.ContainerFromIndex(1)!.Bounds.Width.Should().BeApproximately(more.Bounds.Width, 1);
        f.Resize(940);
        last.Focusable.Should().BeTrue();
        more.IsVisible.Should().BeFalse();
    }
}

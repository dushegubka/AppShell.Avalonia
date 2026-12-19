namespace AppShell.Avalonia.Tests.Controls.Groups;

using AwesomeAssertions;
using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Controls.Sections;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Sections;
using global::AppShell.Avalonia.Tests.Controls.Layouts;

public sealed class NavigationTreeTests
{
    [AvaloniaFact]
    public async Task AssignGroup_BuildsOrderedBranchWithoutChangingTheSectionIndex()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var sales = new SectionGroup { Header = "Sales" };
        var reports = new SectionGroup { Header = "Reports", Parent = sales };
        f.Main.Group = reports;
        f.Other.Group = sales;
        f.Resize(820);

        // Act
        var root = f.Shell.NavigationTree.Single();
        var branch = root.Children.First();
        var leaf = branch.Children.Single();
        root.IsExpanded = false;
        sales.Header = "Distribution";
        reports.Badge = 12;

        // Assert
        root.Group.Should().BeSameAs(sales);
        root.Section.Should().BeNull();
        root.IsExpanded.Should().BeFalse();
        root.IsActive.Should().BeTrue();
        branch.Group.Should().BeSameAs(reports);
        branch.IsExpanded.Should().BeTrue();
        leaf.Item.Should().BeSameAs(f.Main);
        leaf.Section.Should().BeSameAs(f.Main);
        root.Children.Last().Section.Should().BeSameAs(f.Other);
        f.Shell.NavigationTree.Single().Should().BeSameAs(root);
        f.Shell.NavigationItems.Select(i => i.Section).Should().Equal(f.Main, f.Other);
        f.Shell.SelectedIndex.Should().Be(0);
    }

    [AvaloniaFact]
    public async Task MoveSelectedSection_UpdatesTheTreeWithoutChangingStackOrActivatingAnotherSection()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var first = new SectionGroup();
        var second = new SectionGroup();
        f.Main.Group = first;
        f.Resize(820);
        var page = new ContentPage();
        await f.Main.PushAsync(page, null).WaitAsync(TimeSpan.FromSeconds(2));
        var changes = 0;
        f.Shell.PropertyChanged += (_, e) =>
        {
            if (e.Property == AppShell.NavigationTreeProperty)
            {
                changes++;
            }
        };

        // Act
        f.Main.Group = second;
        var moved = f.Shell.NavigationTree[0];
        second.Parent = first;
        var nested = f.Shell.NavigationTree[0];
        f.Main.Group = null;

        // Assert
        moved.Group.Should().BeSameAs(second);
        nested.Group.Should().BeSameAs(first);
        nested.Children.Single().Group.Should().BeSameAs(second);
        f.Shell.NavigationTree.Select(n => n.Section).Should().Equal(f.Main, f.Other);
        changes.Should().Be(3);
        f.Shell.SelectedSection.Should().BeSameAs(f.Main);
        f.Main.CurrentPage.Should().BeSameAs(page);
        f.Main.StackDepth.Should().Be(2);
    }

    [AvaloniaFact]
    public async Task SharedDescription_KeepsExpansionLocal_AndOpensTheCommittedPath()
    {
        // Arrange
        await using var left = new LayoutFixture();
        var group = new SectionGroup();
        left.Other.Group = group;
        left.Resize(900);
        var otherMain = new ShellSection { Id = "home", Content = new ContentPage() };
        var right = new AppShell
        {
            Items = { otherMain, new ShellSection { Id = "team", Group = group, Content = new ContentPage() } },
            SelectedIndex = 0
        };
        var window = new Window { Content = right };
        try
        {
            window.Show();
            window.UpdateLayout();
            var first = left.Shell.NavigationTree.Last();
            var second = right.NavigationTree.Last();

            // Act
            var result = await left.Shell.ShellNavigation.SelectSectionAsync(new ShellSectionId("team"))
                .WaitAsync(TimeSpan.FromSeconds(2));

            // Assert
            result.Should().Be(NavigationResult.Completed);
            first.IsActive.Should().BeTrue();
            first.IsExpanded.Should().BeTrue();
            first.Children.Single().IsActive.Should().BeTrue();
            second.IsActive.Should().BeFalse();
            second.IsExpanded.Should().BeFalse();
            right.ActiveItem.Should().BeSameAs(otherMain);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public async Task DisabledAncestor_RejectsSelectionAndAvailabilityTracksDescendants()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var parent = new SectionGroup { IsEnabled = false };
        f.Other.Group = new SectionGroup { Parent = parent };
        f.Resize(820);
        var node = f.Shell.NavigationTree.Last();
        var leaf = node.Children.Single().Children.Single();

        // Act
        var forbidden = await f.Session.Navigation.SelectSectionAsync(new ShellSectionId("team"))
            .WaitAsync(TimeSpan.FromSeconds(2));
        var canExecute = f.Shell.SelectItemCommand.CanExecute(f.Other);
        f.Shell.ActiveItem = f.Other;
        parent.IsEnabled = true;
        var enabled = leaf.IsEnabled;
        TabbedPage.SetIsTabEnabled(f.Other, false);

        // Assert
        forbidden.Should().Be(NavigationResult.Rejected);
        canExecute.Should().BeFalse();
        f.Shell.ActiveItem.Should().BeSameAs(f.Main);
        enabled.Should().BeTrue();
        node.IsEnabled.Should().BeFalse();
        leaf.IsEnabled.Should().BeFalse();
        f.Shell.NavigationTree.Last().Should().BeSameAs(node);
    }

    [AvaloniaFact]
    public void Parent_Cycle_IsRejectedBeforeMutation()
    {
        // Arrange
        var parent = new SectionGroup();
        var middle = new SectionGroup { Parent = parent };
        var nested = new SectionGroup { Parent = middle };

        // Act
        Action assign = () => parent.Parent = nested;
        Action self = () => parent.Parent = parent;

        // Assert
        assign.Should().Throw<ArgumentException>();
        self.Should().Throw<ArgumentException>();
        parent.Parent.Should().BeNull();
        nested.Parent.Should().BeSameAs(middle);
    }
}

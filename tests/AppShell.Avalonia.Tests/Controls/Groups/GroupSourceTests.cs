namespace AppShell.Avalonia.Tests.Controls.Groups;

using System.Collections.ObjectModel;
using AwesomeAssertions;
using global::AppShell.Avalonia.Navigation.Pages;
using global::Avalonia.Controls.Templates;
using global::Avalonia.VisualTree;
using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Controls.Sections;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Sections;
using global::AppShell.Avalonia.Tests.Controls.Layouts;

public sealed class GroupSourceTests
{
    [AvaloniaFact]
    public async Task Reorder_MaintainsOriginalItemAndStackWithoutRebuildingTemplates()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var group = new SectionGroup { Header = "Tools" };
        var first = new object();
        var second = new object();
        var items = new ObservableCollection<object> { first, second };
        var built = 0;
        f.Shell.Items.Clear();
        f.Shell.SectionTemplate = new FuncDataTemplate<object>((viewModel, _) =>
        {
            built++;
            return new ShellSection
            {
                Id = ReferenceEquals(viewModel, second) ? "second" : "first",
                Group = ReferenceEquals(viewModel, second) ? group : null,
                Content = new ContentPage(), PageTransition = null
            };
        });
        f.Shell.ItemsSource = items;
        f.Shell.NavigationMenu = NavigationMenu.Sidebar;
        f.Resize(980);
        await f.Session.Navigation.SelectSectionAsync(new ShellSectionId("second")).WaitAsync(TimeSpan.FromSeconds(2));
        var section = f.Shell.SelectedSection!;
        var page = new ContentPage();
        await section.PushAsync(page, null).WaitAsync(TimeSpan.FromSeconds(2));
        f.Shell.NavigationTree.Last().IsExpanded = false;

        // Act
        items.Move(1, 0);
        f.Resize(990);
        var moved = f.Shell.NavigationTree.First();
        var collapsed = !moved.IsExpanded;
        var active = f.Shell.ActiveItem;
        var actual = f.Shell.SelectedSection;
        items.Remove(second);
        f.Resize(980);

        // Assert
        built.Should().Be(2);
        collapsed.Should().BeTrue();
        moved.Children.Single().Item.Should().BeSameAs(second);
        active.Should().BeSameAs(second);
        actual.Should().BeSameAs(section);
        f.Shell.NavigationTree.Should().ContainSingle();
        f.Shell.NavigationTree.Single().Item.Should().BeSameAs(first);
    }

    [AvaloniaFact]
    public async Task RenameAndResize_KeepTheSameButtonInstanceAndBindings()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var group = new SectionGroup { Header = "Before" };
        f.Other.Group = group;
        f.Shell.NavigationLayouts.Add(new NavigationLayout
        {
            Menu = NavigationMenu.Sidebar, Placement = Dock.Left
        });
        f.Resize(910);
        var root = f.Shell.NavigationTree.Last();
        var row = f.Shell.GetVisualDescendants().OfType<Button>().Single(b => ReferenceEquals(b.DataContext, root));

        // Act
        group.Header = "After";
        group.Badge = "12";
        f.Resize(920);

        // Assert
        root.Should().BeSameAs(f.Shell.NavigationTree.Last());
        row.Should().BeSameAs(f.Shell.GetVisualDescendants().OfType<Button>()
            .Single(b => ReferenceEquals(b.DataContext, root)));
        row.GetVisualDescendants().OfType<TextBlock>().Select(t => t.Text).Should().Contain(["After", "12"]);
    }

    [AvaloniaFact]
    public async Task DisableDuringGuard_DoesNotCommitOrOpenTheDisabledBranch()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var group = new SectionGroup { Header = "Admin" };
        f.Other.Group = group;
        f.Resize(860);
        var guard = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await f.Session.Navigation.PushAsync(new global::AppShell.Avalonia.Navigation.Pages.ShellPageContent(
            "draft", CanLeaveAsync: _ =>
            {
                started.TrySetResult();
                return new ValueTask<bool>(guard.Task);
            })).WaitAsync(TimeSpan.FromSeconds(2));

        // Act
        var operation = f.Session.Navigation.SelectSectionAsync(new ShellSectionId("team"));
        await started.Task.WaitAsync(TimeSpan.FromSeconds(2));
        group.IsEnabled = false;
        guard.SetResult(true);
        var result = await operation.WaitAsync(TimeSpan.FromSeconds(2));

        // Assert
        result.Should().Be(NavigationResult.Rejected);
        f.Shell.SelectedSection.Should().BeSameAs(f.Main);
        f.Shell.NavigationTree.Last().IsExpanded.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task ReplacingSource_WithDisabledFirstBranch_SelectsFirstAvailableSection()
    {
        // Arrange
        await using var f = new LayoutFixture();
        f.Shell.Items.Clear();
        f.Shell.ItemsSource = new[] { f.Main };
        f.Resize(840);
        var unavailable = new ShellSection
        {
            Header = "Disabled", Group = new SectionGroup { IsEnabled = false }, Content = new ContentPage()
        };

        // Act
        f.Shell.ItemsSource = new[] { unavailable, f.Other };
        f.Resize(840);

        // Assert
        f.Shell.ActiveItem.Should().BeSameAs(f.Other);
        f.Shell.SelectedSection.Should().BeSameAs(f.Other);
        f.Shell.NavigationTree.First().IsActive.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task InitialSelection_WhenAllGroupsAreDisabled_DoesNotLoadAnyPage()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var group = new SectionGroup { IsEnabled = false };
        f.Main.Group = group;
        f.Other.Group = group;

        // Act
        f.Resize(740);

        // Assert
        f.Shell.SelectedSection.Should().BeNull();
        f.Shell.ActiveItem.Should().BeNull();
        f.Shell.NavigationTree.Single().IsEnabled.Should().BeFalse();
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task DisabledInitialSection_DoesNotStartItsFactoryBeforeFallingBack(bool replaceAfterAttach)
    {
        // Arrange
        await using var f = new LayoutFixture();
        f.Shell.Items.Clear();
        var loads = 0;
        var unavailable = new ShellSection
        {
            Group = new SectionGroup { IsEnabled = false },
            RootPageRequest = new ShellPageRequest(_ =>
            {
                loads++;
                return ValueTask.FromResult(new ShellPageContent("private"));
            })
        };
        if (replaceAfterAttach)
        {
            f.Resize(730);
        }

        f.Shell.ItemsSource = new[] { unavailable, f.Other };
        if (!replaceAfterAttach)
        {
            f.Shell.SelectedIndex = 0;
        }

        // Act
        f.Resize(730);

        // Assert
        loads.Should().Be(0);
        f.Shell.SelectedSection.Should().BeSameAs(f.Other);
        f.Shell.NavigationTree.First().IsActive.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task DisabledGroup_NativeSelectionAndFlatPresentationCannotBypassTheGuard()
    {
        // Arrange
        await using var f = new LayoutFixture();
        f.Other.Group = new SectionGroup { Header = "Admin", IsEnabled = false };
        f.Shell.NavigationLayouts.Add(new NavigationLayout { GroupDisplay = GroupDisplay.Flat });
        f.Resize(740);

        // Act
        f.Shell.SelectedItem = f.Other;
        f.Resize(740);

        // Assert
        f.Shell.ActiveItem.Should().BeSameAs(f.Main);
        f.Shell.SelectedIndex.Should().Be(0);
        f.Shell.ContainerFromIndex(1)!.IsEnabled.Should().BeFalse();
    }
}

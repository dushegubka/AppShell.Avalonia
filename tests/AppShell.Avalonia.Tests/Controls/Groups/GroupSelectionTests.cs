namespace AppShell.Avalonia.Tests.Controls.Groups;

using AwesomeAssertions;
using global::Avalonia;
using global::Avalonia.Controls.Presenters;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Controls.Templates;
using global::Avalonia.Headless;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Input;
using global::Avalonia.Interactivity;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Controls.Sections;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Tests.Controls.Layouts;

public sealed class GroupSelectionTests
{
    [AvaloniaFact]
    public async Task Reselect_WithVeto_KeepsThePopupAndEditedPage()
    {
        // Arrange
        await using var f = new LayoutFixture();
        f.Main.Group = new SectionGroup { Header = "Sales" };
        f.Main.ResetOnReselect = true;
        f.Shell.NavigationMenu = NavigationMenu.Bar;
        f.Resize(520);
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await f.Session.Navigation.PushAsync(new ShellPageContent("draft", CanLeaveAsync: _ =>
        {
            started.TrySetResult();
            return ValueTask.FromResult(false);
        })).WaitAsync(TimeSpan.FromSeconds(2));
        var root = f.Shell.NavigationTree.First();
        var button = Row(f.Shell, root);
        Click(button);
        f.Resize(520);
        var popup = (Flyout)FlyoutBase.GetAttachedFlyout(button)!;

        // Act
        Click(Row((Control)popup.Content!, root.Children.Single()));
        await started.Task.WaitAsync(TimeSpan.FromSeconds(2));
        f.Resize(520);

        // Assert
        popup.IsOpen.Should().BeTrue();
        f.Main.StackDepth.Should().Be(2);
        f.Shell.SelectedSection.Should().BeSameAs(f.Main);
    }

    [AvaloniaFact]
    public async Task Inline_RightArrowExpandsGroup_DownArrowFocusesChild()
    {
        // Arrange
        await using var f = new LayoutFixture();
        f.Other.Group = new SectionGroup { Header = "Sales" };
        f.Shell.NavigationMenu = NavigationMenu.Sidebar;
        f.Resize(820);
        var root = f.Shell.NavigationTree.Last();
        Row(f.Shell, root).Focus(NavigationMethod.Tab).Should().BeTrue();

        // Act
        f.Window.KeyPress(Key.Right, RawInputModifiers.None, PhysicalKey.ArrowRight, null);
        f.Resize(820);
        f.Window.KeyPress(Key.Down, RawInputModifiers.None, PhysicalKey.ArrowDown, null);
        f.Resize(820);

        // Assert
        root.IsExpanded.Should().BeTrue();
        Row(f.Shell, root.Children.Single()).IsFocused.Should().BeTrue();
        f.Shell.ActiveItem.Should().BeSameAs(f.Main);
    }

    [AvaloniaFact]
    public async Task Resize_TransfersKeyboardFocusToTheSameBranch()
    {
        // Arrange
        await using var f = new LayoutFixture();
        f.Other.Group = new SectionGroup { Header = "Sales" };
        f.Shell.NavigationLayouts.Add(new NavigationLayout { Menu = NavigationMenu.Bar });
        f.Shell.NavigationLayouts.Add(new NavigationLayout
            { MinWidth = 720, Menu = NavigationMenu.Sidebar, Placement = Dock.Left });
        f.Resize(710);
        var group = f.Shell.NavigationTree.Last();
        Row(f.Shell, group).Focus(NavigationMethod.Tab).Should().BeTrue();

        // Act
        f.Resize(720);

        // Assert
        Row(f.Shell, group).IsFocused.Should().BeTrue();
        f.Shell.ActiveItem.Should().BeSameAs(f.Main);
    }

    [AvaloniaFact]
    public async Task More_RetainsTemplatesForDataHeaders()
    {
        // Arrange
        await using var f = new LayoutFixture();
        f.Main.Header = null;
        f.Other.Group = new SectionGroup { Header = "Sales" };
        f.Shell.NavigationMenu = NavigationMenu.Bar;
        f.Shell.NavigationGroupTemplate =
            new FuncDataTemplate<SectionGroup>((_, _) => new TextBlock { Text = "Custom group" });
        f.Shell.NavigationItemTemplate =
            new FuncDataTemplate<ShellNavigationItem>((_, _) => new TextBlock { Text = "Custom section" });
        f.Resize(100);
        var more = f.Shell.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "PART_OverflowButton");

        // Act
        Click(more);
        f.Resize(100);
        var popup = (Flyout)FlyoutBase.GetAttachedFlyout(more)!;

        // Assert
        ((Control)popup.Content!).GetVisualDescendants().OfType<TextBlock>().Select(t => t.Text)
            .Should().Contain(["Custom group", "Custom section"]);
    }

    [AvaloniaFact]
    public async Task More_ChangingATemplatedHeaderToAVisual_DoesNotAttachItTwice()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var group = new SectionGroup { Header = "Sales" };
        f.Other.Group = group;
        f.Shell.NavigationMenu = NavigationMenu.Bar;
        f.Shell.NavigationGroupTemplate = new FuncDataTemplate<SectionGroup?>((g, _) =>
        {
            var presenter = new ContentPresenter();
            if (g is not null)
            {
                presenter.Bind(ContentPresenter.ContentProperty, g.GetObservable(SectionGroup.HeaderProperty));
            }

            return presenter;
        });
        f.Resize(100);
        var more = f.Shell.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "PART_OverflowButton");
        Click(more);
        f.Resize(100);
        var popup = (Flyout)FlyoutBase.GetAttachedFlyout(more)!;
        var title = new TextBlock { Text = "New sales" };

        // Act
        group.Header = title;
        f.Resize(100);

        // Assert
        f.Shell.GetVisualDescendants().Should().Contain(title);
        ((Control)popup.Content!).GetVisualDescendants().OfType<TextBlock>()
            .Should().Contain(t => t.Text == "New sales" && t != title);
    }

    private static Button Row(Control host, NavigationNode node) => host.GetVisualDescendants().OfType<Button>()
        .Single(button => ReferenceEquals(button.DataContext, node));

    private static void Click(Button button) => button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
}

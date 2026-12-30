namespace AppShell.Avalonia.Tests.Controls.Layouts;

using AwesomeAssertions;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Templates;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Interactivity;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Controls.Sections;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;

public sealed class MenuTemplateTests
{
    [AvaloniaFact]
    public async Task Resize_SharedTemplateAcrossAllMenus_KeepsMenuAndBothPageInstances()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var builds = 0;
        var template = new FuncDataTemplate<AppShell>((owner, _) =>
        {
            owner.Should().BeSameAs(f.Shell);
            builds++;
            return new Button { Content = "Custom" };
        });
        f.Shell.NavigationLayouts.Add(new NavigationLayout { MenuTemplate = template });
        f.Shell.NavigationLayouts.Add(new NavigationLayout
            { MinWidth = 500, Menu = NavigationMenu.Tabs, Placement = Dock.Top, MenuTemplate = template });
        f.Shell.NavigationLayouts.Add(new NavigationLayout
            { MinWidth = 700, Menu = NavigationMenu.Drawer, Placement = Dock.Left, MenuTemplate = template });
        f.Shell.NavigationLayouts.Add(new NavigationLayout
        {
            MinWidth = 900, Menu = NavigationMenu.Rail, Placement = Dock.Left,
            ShowExpandButton = true, MenuTemplate = template
        });
        f.Shell.NavigationLayouts.Add(new NavigationLayout
            { MinWidth = 1100, Menu = NavigationMenu.Sidebar, Placement = Dock.Left, MenuTemplate = template });
        f.Resize(420);
        var original = MenuContent(f);
        var editor = new TextBox { Text = "draft" };
        var detail = new ContentPage { Content = editor };
        var other = new ContentPage();
        await f.Other.PushAsync(other).WaitAsync(TimeSpan.FromSeconds(5));
        await f.Session.Navigation.PushAsync(new ShellPageRequest(detail)).WaitAsync(TimeSpan.FromSeconds(5));
        f.Resize(420);
        var detached = 0;
        detail.DetachedFromVisualTree += (_, _) => detached++;

        // Act
        foreach (var width in new[] { 450, 600, 720, 940, 1200, 420 })
        {
            f.Resize(width);
        }

        // Assert
        builds.Should().Be(1);
        MenuContent(f).Should().BeSameAs(original);
        original.DataContext.Should().BeSameAs(f.Shell);
        detached.Should().Be(0);
        f.Main.CurrentPage.Should().BeSameAs(detail);
        f.Main.StackDepth.Should().Be(2);
        f.Other.CurrentPage.Should().BeSameAs(other);
        editor.Text.Should().Be("draft");
        editor.IsAttachedToVisualTree().Should().BeTrue();
    }

    [AvaloniaFact]
    public async Task Resize_ThresholdChangesTemplate_RestoresOriginalMenuOnBothSides()
    {
        // Arrange
        await using var f = new LayoutFixture();
        f.Shell.NavigationLayouts.Add(new NavigationLayout());
        f.Shell.NavigationLayouts.Add(new NavigationLayout
        {
            MinWidth = 600, MenuTemplate = new FuncDataTemplate<AppShell>((_, _) => new Button())
        });
        f.Shell.NavigationLayouts.Add(new NavigationLayout
        {
            MinWidth = 800, MenuTemplate = new FuncDataTemplate<AppShell>((_, _) => new TextBox())
        });
        f.Resize(599);
        var builtIn = MenuContent(f);

        // Act
        f.Resize(600);
        var first = MenuContent(f);
        f.Resize(800);
        var second = MenuContent(f);
        f.Shell.NavigationLayouts.Clear();
        f.Shell.NavigationMenu = NavigationMenu.Bar;
        f.Resize(800);

        // Assert
        first.Should().BeOfType<Button>();
        second.Should().BeOfType<TextBox>();
        first.IsAttachedToVisualTree().Should().BeFalse();
        second.IsAttachedToVisualTree().Should().BeFalse();
        MenuContent(f).Should().BeSameAs(builtIn);
        f.Shell.SelectedIndex = 1;
        f.Resize(800);
        f.Other.IsAttachedToVisualTree().Should().BeTrue();
        f.Main.IsAttachedToVisualTree().Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task Rail_ExpansionAndBack_ReuseTheTemplateAndUpdateItsBinding()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var builds = 0;
        f.Shell.NavigationLayouts.Add(new NavigationLayout
        {
            Menu = NavigationMenu.Rail, Placement = Dock.Left, ShowExpandButton = true,
            ExpansionMode = SplitViewDisplayMode.Overlay,
            MenuTemplate = new FuncDataTemplate<AppShell>((owner, _) =>
            {
                builds++;
                var label = new TextBlock();
                label[!TextBlock.IsVisibleProperty] = owner![!AppShell.IsRailExpandedProperty];
                return label;
            })
        });
        f.Resize(900);
        var original = MenuContent(f);
        var page = f.Main.CurrentPage;

        // Act
        f.RailToggle.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        f.Resize(900);
        var expanded = original.IsEffectivelyVisible;
        var back = await f.Session.Navigation.GoBackAsync().WaitAsync(TimeSpan.FromSeconds(5));
        f.Resize(900);

        // Assert
        expanded.Should().BeTrue();
        back.Should().Be(NavigationResult.Completed);
        original.IsVisible.Should().BeFalse();
        builds.Should().Be(1);
        MenuContent(f).Should().BeSameAs(original);
        f.Main.CurrentPage.Should().BeSameAs(page);
    }

    [AvaloniaFact]
    public async Task Groups_CustomMenuWinsAndRestoresTreeWhenDisabled()
    {
        // Arrange
        await using var f = new LayoutFixture();
        f.Other.Group = new SectionGroup { Header = "Tools" };
        f.Shell.NavigationLayouts.Add(new NavigationLayout
            { Menu = NavigationMenu.Sidebar, Placement = Dock.Left });
        f.Shell.NavigationLayouts.Add(new NavigationLayout
        {
            MinWidth = 720, Menu = NavigationMenu.Sidebar, Placement = Dock.Left,
            MenuTemplate = new FuncDataTemplate<AppShell>((_, _) => new Button())
        });
        f.Resize(720);

        // Act
        f.Other.Group = new SectionGroup { Header = "Changed" };
        f.Resize(740);
        var custom = MenuContent(f);
        f.Resize(710);

        // Assert
        custom.Should().BeOfType<Button>();
        MenuContent(f).Should().BeOfType<TreeView>();
    }

    [AvaloniaTheory]
    [InlineData(NavigationMenu.Rail)]
    [InlineData(NavigationMenu.Drawer)]
    public async Task Selection_OverlayStaysOnVetoAndClosesOnCommit(NavigationMenu menu)
    {
        // Arrange
        await using var f = new LayoutFixture();
        var allow = false;
        var selected = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        f.Shell.PropertyChanged += (_, change) =>
        {
            if (change.Property == AppShell.SelectedSectionProperty && ReferenceEquals(change.NewValue, f.Other))
            {
                selected.TrySetResult();
            }
        };

        var button = new Button { Content = "Team" };
        f.Shell.NavigationLayouts.Add(new NavigationLayout
        {
            Menu = menu, Placement = Dock.Left, ShowExpandButton = true, ExpansionMode = SplitViewDisplayMode.Overlay,
            MenuTemplate = new FuncDataTemplate<AppShell>((owner, _) =>
            {
                button.Command = owner!.SelectItemCommand;
                button.CommandParameter = f.Other;
                return button;
            })
        });
        f.Resize(920);
        await f.Session.Navigation.PushAsync(new ShellPageContent("draft", CanLeaveAsync: _ =>
            ValueTask.FromResult(allow))).WaitAsync(TimeSpan.FromSeconds(5));
        var toggle = menu == NavigationMenu.Rail
            ? f.RailToggle
            : f.Shell.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "PART_NavigationToggle");
        toggle.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        f.Resize(920);

        // Act
        button.Command!.Execute(button.CommandParameter);
        f.Resize(920);
        var stayed = f.Shell.SelectedSection == f.Main && button.IsEffectivelyVisible &&
                     button.IsAttachedToVisualTree();
        allow = true;
        button.Command.Execute(button.CommandParameter);
        await selected.Task.WaitAsync(TimeSpan.FromSeconds(5));
        f.Resize(920);

        // Assert
        stayed.Should().BeTrue();
        f.Shell.SelectedSection.Should().BeSameAs(f.Other);
        f.Shell.IsRailExpanded.Should().BeFalse();
        f.Shell.GetVisualDescendants().OfType<DrawerPage>().Should().NotContain(d => d.IsOpen);
    }

    private static Control MenuContent(LayoutFixture f) =>
        (Control)f.Shell.GetVisualDescendants().OfType<ScrollViewer>()
            .Single(s => s.Name == "PART_NavigationScroll").Content!;
}

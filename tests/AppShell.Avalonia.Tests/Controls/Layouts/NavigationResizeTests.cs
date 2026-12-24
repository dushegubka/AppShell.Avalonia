namespace AppShell.Avalonia.Tests.Controls.Layouts;

using AwesomeAssertions;
using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Styling;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Controls.Sections;
using global::Avalonia.Controls.Templates;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;

public sealed class NavigationResizeTests
{
    [AvaloniaTheory]
    [InlineData(1039, 1040, false)]
    [InlineData(1040, 1039, false)]
    [InlineData(1039, 1040, true)]
    [InlineData(1040, 1039, true)]
    public async Task SwitchingRailAndSidebar_AttachesOnlyTheDestinationRows(int from, int to, bool custom)
    {
        // Arrange
        await using var f = new LayoutFixture();
        f.Other.Group = new SectionGroup { Header = "Tools" };
        var icon = new Border { Width = 16, Height = 16 };
        f.Main.Icon = icon;
        var presenter = new NavigationItemsPresenter();
        var template = custom ? new FuncDataTemplate<AppShell>((_, _) => presenter) : null;
        f.Shell.NavigationLayouts.Add(new NavigationLayout
        {
            Menu = NavigationMenu.Rail, Placement = Dock.Left, ShowExpandButton = true, Width = 72,
            MenuTemplate = template
        });
        f.Shell.NavigationLayouts.Add(new NavigationLayout
        {
            MinWidth = 1040, Menu = NavigationMenu.Sidebar, Placement = Dock.Left,
            Theme = new ControlTheme(typeof(Border)), Width = 224, MenuTemplate = template
        });
        f.Resize(from);
        var previous = icon.GetVisualAncestors().OfType<Button>().First();
        var reattached = 0;
        var attached = 0;
        var replacements = 0;
        presenter.PropertyChanged += (_, change) =>
        {
            if (change.Property == Decorator.ChildProperty && change.NewValue is Control)
            {
                replacements++;
            }
        };
        previous.AttachedToVisualTree += (_, _) => reattached++;
        icon.AttachedToVisualTree += (_, _) => attached++;

        // Act
        f.Resize(to);

        // Assert
        reattached.Should().Be(0);
        attached.Should().Be(1);
        replacements.Should().Be(custom ? 1 : 0);
        icon.IsEffectivelyVisible.Should().BeTrue();
        f.Shell.NavigationMenu.Should().Be(to == 1040 ? NavigationMenu.Sidebar : NavigationMenu.Rail);
    }

    [AvaloniaFact]
    public async Task LeavingThemedSidebar_UsesFinalGroupTemplateOnce()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var builds = 0;
        f.Other.Group = new SectionGroup { Header = "Tools" };
        f.Shell.NavigationLayouts.Add(new NavigationLayout
        {
            Menu = NavigationMenu.Sidebar, Placement = Dock.Left,
            GroupTemplate = new FuncDataTemplate<SectionGroup>((group, _) =>
            {
                builds++;
                return new TextBlock { Text = group!.Header?.ToString() };
            })
        });
        f.Shell.NavigationLayouts.Add(new NavigationLayout
        {
            MinWidth = 1040, Menu = NavigationMenu.Sidebar, Placement = Dock.Left,
            Theme = new ControlTheme(typeof(Border))
        });
        f.Resize(1050);

        // Act
        f.Resize(1039);
        f.Resize(1037);

        // Assert
        builds.Should().Be(1);
    }

    [AvaloniaFact]
    public async Task FirstRuleAddedWhileNarrow_CrossingThresholdDoesNotDetachPage()
    {
        // Arrange
        await using var f = new LayoutFixture();
        f.Resize(580);
        f.Shell.NavigationLayouts.Add(new NavigationLayout
        {
            MinWidth = 1000, Menu = NavigationMenu.Sidebar, Placement = Dock.Left
        });
        f.Resize(580);
        var page = f.Main.CurrentPage!;
        var detached = 0;
        page.DetachedFromVisualTree += (_, _) => detached++;

        // Act
        f.Resize(1060);
        f.Resize(520);

        // Assert
        detached.Should().Be(0);
        f.Shell.NavigationLayouts.Clear();
        f.Resize(520);
        f.Shell.GetVisualDescendants().OfType<DrawerPage>().Should().BeEmpty();
    }

    [AvaloniaFact]
    public async Task ChangingEdges_ReusesHeadersAndPreservesCurrentEditorFocus()
    {
        // Arrange
        await using var f = new LayoutFixture();
        f.Shell.NavigationLayouts.Add(new NavigationLayout());
        f.Shell.NavigationLayouts.Add(new NavigationLayout
        {
            MinWidth = 700, Menu = NavigationMenu.Rail, Placement = Dock.Left
        });
        f.Resize(450);
        var editor = new TextBox { Text = "draft" };
        await f.Session.Navigation.PushAsync(new ShellPageRequest(new ContentPage { Content = editor }))
            .WaitAsync(TimeSpan.FromSeconds(5));
        f.Resize(450);
        var header = f.Shell.ContainerFromIndex(1);
        editor.Focus().Should().BeTrue();

        // Act
        f.Resize(880);

        // Assert
        f.Shell.ContainerFromIndex(1).Should().BeSameAs(header);
        f.Window.FocusManager.GetFocusedElement().Should().BeSameAs(editor);
        ((TabItem)header!).TabStripPlacement.Should().Be(Dock.Left);
    }

    [AvaloniaFact]
    public async Task OverflowAndRail_UseTheSameSelectionAndRestoreHiddenTabs()
    {
        // Arrange
        await using var f = new LayoutFixture();
        for (var index = 0; index < 8; index++)
        {
            f.Shell.Items.Add(new ShellSection
                { Header = "Section " + index, Icon = "S", Content = new ContentPage() });
        }

        f.Shell.NavigationLayouts.Add(new NavigationLayout());
        f.Shell.NavigationLayouts.Add(new NavigationLayout
        {
            MinWidth = 700, Placement = Dock.Right, Menu = NavigationMenu.Rail, Labels = NavigationLabels.Never
        });
        f.Resize(310);
        var more = f.Shell.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "PART_OverflowButton");
        var flyout = (MenuFlyout)more.Flyout!;
        more.IsEffectivelyVisible.Should().BeTrue();

        // Act
        var item = (MenuItem)flyout.Items[^1]!;
        item.Command!.Execute(item.CommandParameter);
        f.Resize(310);
        var current = f.Shell.SelectedSection;
        f.Resize(930);

        // Assert
        current.Should().BeSameAs(f.Shell.Items[^1]);
        f.Shell.SelectedSection.Should().BeSameAs(current);
        more.IsVisible.Should().BeFalse();
        f.Shell.ContainerFromIndex(9)!.Focusable.Should().BeTrue();
        f.Shell.ContainerFromIndex(9)!.Bounds.Width.Should().BePositive();
    }

    [AvaloniaFact]
    public async Task ViewModelSections_ResizeDoesNotRebuildSectionsOrReplaceContent()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var built = 0;
        f.Shell.Items.Clear();
        f.Shell.SectionTemplate = new FuncDataTemplate<string>((title, _) =>
        {
            built++;
            return new ShellSection { Header = title, Content = new ContentPage(), PageTransition = null };
        });
        f.Shell.ItemsSource = new[] { "One", "Two" };
        f.Shell.SelectedIndex = 0;
        f.Shell.NavigationLayouts.Add(new NavigationLayout { Menu = NavigationMenu.Tabs, Placement = Dock.Top });
        f.Shell.NavigationLayouts.Add(new NavigationLayout
            { MinWidth = 700, Menu = NavigationMenu.Sidebar, Placement = Dock.Left });
        f.Resize(480);
        var original = f.Shell.SelectedSection!;

        // Act
        f.Resize(840);
        f.Resize(480);

        // Assert
        built.Should().Be(2);
        f.Shell.SelectedSection.Should().BeSameAs(original);
        original.IsAttachedToVisualTree().Should().BeTrue();
    }
}

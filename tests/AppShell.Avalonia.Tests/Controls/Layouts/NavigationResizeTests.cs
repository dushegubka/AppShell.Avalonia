namespace AppShell.Avalonia.Tests.Controls.Layouts;

using AwesomeAssertions;
using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Controls.Sections;
using global::Avalonia.Controls.Templates;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;

public sealed class NavigationResizeTests
{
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
    public async Task ModelSections_ResizeDoesNotRebuildSectionsOrReplaceContent()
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

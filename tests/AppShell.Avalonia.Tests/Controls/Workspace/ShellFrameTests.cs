namespace AppShell.Avalonia.Tests.Controls.Workspace;

using AwesomeAssertions;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Tests.Controls.Layouts;
using global::Avalonia.Controls.Templates;
using global::Avalonia.Controls.Presenters;

public sealed class ShellFrameTests
{
    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task HeaderAndFooter_StayOutsideAllDrawersAndNavigation(bool menus)
    {
        // Arrange
        await using var f = new LayoutFixture();
        if (menus)
        {
            f.Shell.NavigationLayouts.Add(new NavigationLayout { Menu = NavigationMenu.Rail, Placement = Dock.Left });
        }

        var header = new Border { Height = 50 };
        var footer = new Border { Height = 40 };
        f.Shell.Header = header;
        f.Shell.Footer = footer;
        var drawer = new DrawerPage { Drawer = "project", DrawerLength = 160, IsOpen = true };
        f.Shell.Drawers.Add(drawer);

        // Act
        f.Resize(840);

        // Assert
        header.Bounds.Width.Should().Be(840);
        footer.Bounds.Width.Should().Be(840);
        header.TranslatePoint(default, f.Shell)!.Value.Y.Should().Be(0);
        footer.TranslatePoint(default, f.Shell)!.Value.Y.Should().Be(540);
        drawer.TranslatePoint(default, f.Shell)!.Value.Y.Should().Be(50);
        drawer.Bounds.Height.Should().Be(490);
        f.Shell.Items.Count.Should().Be(2);
    }

    [AvaloniaFact]
    public async Task EmptyFrame_ExcludesUnusedPresentersFromLayoutAndRestoresOnlyActiveContent()
    {
        // Arrange
        await using var f = new LayoutFixture();
        f.Shell.NavigationMenu = NavigationMenu.Tabs;
        f.Resize(950);
        var header = f.Shell.GetVisualDescendants().OfType<ContentPresenter>()
            .Single(p => p.Name == "PART_ShellHeader");
        var footer = f.Shell.GetVisualDescendants().OfType<ContentPresenter>()
            .Single(p => p.Name == "PART_ShellFooter");
        var initial = header.IsEffectivelyVisible || footer.IsEffectivelyVisible;

        // Act
        f.Shell.Header = new TextBox { Text = "Search" };
        f.Resize(950);

        // Assert
        initial.Should().BeFalse();
        header.IsEffectivelyVisible.Should().BeTrue();
        footer.IsEffectivelyVisible.Should().BeFalse();
        f.Shell.Header = null;
        f.Resize(950);
        header.IsEffectivelyVisible.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task ReplaceFrameContent_DoesNotRecreateTheEditorOrLoseDataContext()
    {
        // Arrange
        await using var f = new LayoutFixture();
        f.Shell.NavigationMenu = NavigationMenu.Tabs;
        var context = new object();
        f.Shell.DataContext = context;
        f.Resize(810);
        var page = f.Main.CurrentPage!;
        var detached = 0;
        page.DetachedFromVisualTree += (_, _) => detached++;
        var header = new TextBox { Text = "tools" };
        f.Shell.Header = header;
        f.Resize(810);

        // Act
        var inherited = header.DataContext;
        f.Shell.Header = null;
        f.Shell.FooterTemplate = new FuncDataTemplate<string>((title, _) => new TextBlock { Text = title + "!" });
        f.Shell.Footer = "Ready";
        f.Resize(510);

        // Assert
        inherited.Should().BeSameAs(context);
        header.IsAttachedToVisualTree().Should().BeFalse();
        f.Shell.GetVisualDescendants().OfType<TextBlock>().Should().Contain(t => t.Text == "Ready!");
        detached.Should().Be(0);
        page.IsAttachedToVisualTree().Should().BeTrue();
    }
}

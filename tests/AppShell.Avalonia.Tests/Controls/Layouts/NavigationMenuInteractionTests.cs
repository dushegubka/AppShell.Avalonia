namespace AppShell.Avalonia.Tests.Controls.Layouts;

using AwesomeAssertions;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Controls.Sections;
using global::Avalonia.Markup.Xaml.Styling;
using global::Avalonia.Controls.Templates;
using global::Avalonia.Headless;
using global::Avalonia.Input;
using global::Avalonia.Interactivity;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;

public sealed class NavigationMenuInteractionTests
{
    private static readonly TimeSpan _timeout = TimeSpan.FromSeconds(5);

    [AvaloniaFact]
    public async Task ReplacingTemplate_HandsOffTheSameSelectedSection()
    {
        // Arrange
        await using var f = new LayoutFixture();
        f.Shell.NavigationLayouts.Add(new NavigationLayout());
        f.Resize(420);
        var page = f.Main.CurrentPage!;
        var template = (IControlTemplate)Resources()["CustomShellTemplate"]!;

        // Act
        f.Shell.Template = template;
        f.Resize(680);

        // Assert
        f.Shell.SelectedSection.Should().BeSameAs(f.Main);
        f.Main.CurrentPage.Should().BeSameAs(page);
        page.IsAttachedToVisualTree().Should().BeTrue();
        f.Shell.ClearValue(global::Avalonia.Controls.Primitives.TemplatedControl.TemplateProperty);
        f.Resize(680);
        page.IsAttachedToVisualTree().Should().BeTrue();
    }

    [AvaloniaFact]
    public async Task Drawer_SelectionRespectsLeaveGuardAndClosesOnCommit()
    {
        // Arrange
        await using var f = new LayoutFixture();
        f.Shell.NavigationMenu = NavigationMenu.Drawer;
        f.Shell.TabStripPlacement = Dock.Left;
        f.Resize(540);
        var allowed = false;
        var checkedOnce = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await f.Session.Navigation.PushAsync(new ShellPageContent("draft", CanLeaveAsync: _ =>
        {
            checkedOnce.TrySetResult();
            return ValueTask.FromResult(allowed);
        })).WaitAsync(_timeout);
        OpenDrawer(f);
        var drawer = f.Shell.GetVisualDescendants().OfType<DrawerPage>().Single();

        // Act
        f.Shell.SelectItemCommand.Execute(f.Other);
        await checkedOnce.Task.WaitAsync(_timeout);
        f.Resize(540);

        // Assert
        drawer.IsOpen.Should().BeTrue();
        f.Shell.SelectedSection.Should().BeSameAs(f.Main);
        allowed = true;
        await f.Session.Navigation
            .SelectSectionAsync(new global::AppShell.Avalonia.Navigation.Sections.ShellSectionId("team"))
            .WaitAsync(_timeout);
        f.Resize(540);
        drawer.IsOpen.Should().BeFalse();
        f.Shell.SelectedSection.Should().BeSameAs(f.Other);
        f.Other.IsAttachedToVisualTree().Should().BeTrue();
    }

    [AvaloniaFact]
    public async Task Drawer_BackThroughNavigatorClosesMenuWithoutPoppingPage()
    {
        // Arrange
        await using var f = new LayoutFixture();
        f.Shell.NavigationMenu = NavigationMenu.Drawer;
        f.Resize(540);
        await f.Session.Navigation.PushAsync(new ShellPageRequest("draft")).WaitAsync(_timeout);
        OpenDrawer(f);
        var drawer = f.Shell.GetVisualDescendants().OfType<DrawerPage>().Single();

        // Act
        var result = await f.Session.Navigation.GoBackAsync().WaitAsync(_timeout);

        // Assert
        result.Should().Be(NavigationResult.Completed);
        drawer.IsOpen.Should().BeFalse();
        f.Main.StackDepth.Should().Be(2);
    }

    [AvaloniaFact]
    public async Task Drawer_ResizeAndEscape_CloseTheMenuAndRestoreAccess()
    {
        // Arrange
        await using var f = new LayoutFixture();
        f.Shell.NavigationLayouts.Add(new NavigationLayout { Menu = NavigationMenu.Drawer, Placement = Dock.Left });
        f.Shell.NavigationLayouts.Add(new NavigationLayout { Menu = NavigationMenu.Tabs, MinWidth = 640 });
        f.Resize(540);
        OpenDrawer(f);
        var drawer = f.Shell.GetVisualDescendants().OfType<DrawerPage>().Single();

        // Act
        f.Window.KeyPress(Key.Escape, RawInputModifiers.None, PhysicalKey.Escape, null);
        var escaped = !drawer.IsOpen;
        OpenDrawer(f);
        f.Resize(720);

        // Assert
        escaped.Should().BeTrue();
        drawer.IsOpen.Should().BeFalse();
        f.Shell.ContainerFromIndex(0)!.IsEffectivelyVisible.Should().BeTrue();
        f.Shell.ContainerFromIndex(0)!.IsAttachedToVisualTree().Should().BeTrue();
    }

    [AvaloniaFact]
    public async Task Resizing_PreservesTheSelectedSectionContentTemplate()
    {
        // Arrange
        await using var f = new LayoutFixture();
        f.Shell.NavigationLayouts.Add(new NavigationLayout());
        f.Shell.NavigationLayouts.Add(new NavigationLayout
        {
            MinWidth = 680, Placement = Dock.Left, Menu = NavigationMenu.Sidebar
        });
        var builds = 0;
        f.Shell.ContentTemplate = new FuncDataTemplate<ShellSection>((section, _) =>
        {
            builds++;
            return new TextBlock { Text = section.Id };
        });
        f.Resize(460);

        // Act
        f.Resize(800);
        f.Resize(420);

        // Assert
        builds.Should().Be(1);
        f.Shell.GetVisualDescendants().OfType<TextBlock>().Should().Contain(b => b.Text == "mail");
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Drawer_ClickTab_ClosesOnSelectionOrReselection(bool current)
    {
        // Arrange
        await using var f = new LayoutFixture();
        f.Shell.NavigationMenu = NavigationMenu.Drawer;
        f.Shell.TabStripPlacement = Dock.Left;
        f.Resize(540);
        OpenDrawer(f);
        var drawer = f.Shell.GetVisualDescendants().OfType<DrawerPage>().Single();
        var tab = f.Shell.ContainerFromIndex(current ? 0 : 1)!;
        var point = tab.TranslatePoint(new Point(18, 18), f.Window)!.Value;

        // Act
        f.Window.MouseDown(point, MouseButton.Left);
        f.Window.MouseUp(point, MouseButton.Left);
        f.Resize(540);

        // Assert
        f.Shell.SelectedSection.Should().BeSameAs(current ? f.Main : f.Other);
        drawer.IsOpen.Should().BeFalse();
    }

    private static IResourceDictionary Resources()
    {
        var source = new Uri("avares://AppShell.Avalonia.Tests/Controls/Layouts/NavigationLayouts.axaml");
        return new ResourceInclude(source) { Source = source }.Loaded;
    }

    [AvaloniaFact]
    public void CompiledXaml_SelectsLayoutForTheArrangedWidth()
    {
        // Arrange
        var template = (IDataTemplate)Resources()["ConfiguredShell"]!;
        var shell = (AppShell)template.Build(null)!;
        var size = new Size(700, 500);

        // Act
        shell.Measure(size);
        shell.Arrange(new Rect(size));

        // Assert
        shell.NavigationMenu.Should().Be(NavigationMenu.Rail);
        shell.TabStripPlacement.Should().Be(Dock.Right);
        shell.NavigationLayouts[1].Margin.Should().Be(new Thickness(9, 7));
    }

    private static void OpenDrawer(LayoutFixture f)
    {
        var toggle = f.Shell.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "PART_NavigationToggle");
        toggle.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        f.Resize(540);
    }
}

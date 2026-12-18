namespace AppShell.Avalonia.Tests.Controls.Drawers;

using AwesomeAssertions;
using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Tests.Controls.Layouts;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Controls.Templates;
using global::Avalonia.Markup.Xaml.Styling;

public sealed class DrawerBindingTests
{
    [AvaloniaFact]
    public async Task IsOpen_TwoWayBindingStaysLiveAfterBackAndContentEdits()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var source = new ToggleButton { Content = "Draft", IsChecked = false };
        var template = (IDataTemplate)Resources()["Workspace"]!;
        var shell = (AppShell)template.Build(source)!;
        shell.DataContext = source;
        shell.Session = f.Session;
        f.Window.Content = shell;
        f.Resize(780);
        var search = shell.Drawers[0];
        var field = (TextBox)search.Drawer!;

        // Act
        source.IsChecked = true;
        f.Resize(780);
        var opened = search.IsOpen;
        field.SetCurrentValue(TextBox.TextProperty, "Saved text");
        var result = await f.Session.Navigation.GoBackAsync().WaitAsync(TimeSpan.FromSeconds(5));

        // Assert
        opened.Should().BeTrue();
        result.Should().Be(NavigationResult.Completed);
        source.IsChecked.Should().BeFalse();
        source.Content.Should().Be("Saved text");
        source.IsChecked = true;
        f.Resize(780);
        search.IsOpen.Should().BeTrue();
        search.Drawer.Should().BeSameAs(field);
        field.Text.Should().Be("Saved text");
        shell.Items.Count.Should().Be(1);
    }

    [AvaloniaFact]
    public async Task ClosedDrawer_DoesNotTakeKeyboardFocus()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var field = new TextBox();
        var drawer = new DrawerPage { Drawer = field };
        f.Shell.Drawers.Add(drawer);
        f.Resize(720);

        // Act
        var before = field.Focus();
        drawer.IsOpen = true;
        f.Resize(720);
        var during = field.Focus();
        drawer.IsOpen = false;
        f.Resize(720);

        // Assert
        before.Should().BeFalse();
        during.Should().BeTrue();
        field.Focus().Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task ReplacingShellTemplate_PreservesOpenOrderAndInput()
    {
        // Arrange
        await using var f = new LayoutFixture();
        f.Shell.NavigationLayouts.Add(new NavigationLayout());
        var first = new DrawerPage { Drawer = new TextBox { Text = "draft" } };
        var second = new DrawerPage { DrawerPlacement = DrawerPlacement.Right, Drawer = "inspector" };
        f.Shell.Drawers.Add(first);
        f.Shell.Drawers.Add(second);
        f.Resize(840);
        second.IsOpen = true;
        first.IsOpen = true;
        f.Resize(840);

        // Act
        f.Shell.Template = (IControlTemplate)Resources()["Alternate"]!;
        f.Resize(840);
        await f.Session.Navigation.GoBackAsync().WaitAsync(TimeSpan.FromSeconds(5));

        // Assert
        first.IsOpen.Should().BeFalse();
        second.IsOpen.Should().BeTrue();
        first.Drawer.Should().BeOfType<TextBox>().Which.Text.Should().Be("draft");
        second.IsAttachedToVisualTree().Should().BeTrue();
    }

    [AvaloniaFact]
    public async Task Removal_LeavesTheCallersDockValueIntact()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var drawer = new DrawerPage { Drawer = "files", DrawerPlacement = DrawerPlacement.Right };
        DockPanel.SetDock(drawer, Dock.Bottom);
        f.Shell.Drawers.Add(drawer);
        f.Resize(800);

        // Act
        f.Shell.Drawers.Remove(drawer);

        // Assert
        DockPanel.GetDock(drawer).Should().Be(Dock.Bottom);
    }

    private static IResourceDictionary Resources()
    {
        var uri = new Uri("avares://AppShell.Avalonia.Tests/Controls/Drawers/Workspace.axaml");
        return new ResourceInclude(uri) { Source = uri }.Loaded;
    }
}

namespace AppShell.Avalonia.Tests.Controls.Workspace;

using AwesomeAssertions;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Tests.Controls.Layouts;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Controls.Templates;
using global::Avalonia.Headless;
using global::Avalonia.Input;
using global::Avalonia.Interactivity;
using global::Avalonia.Layout;
using global::AppShell.Avalonia.Navigation.Contracts;

public sealed class WorkspaceTransitionTests
{
    [AvaloniaFact]
    public async Task Resizable_LargeBoundLength_TracksChangesEvenWhenClamped()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var panel = new DrawerPage { Drawer = "props", IsOpen = true };
        var source = new Border { Width = 560 };
        using var binding = panel.Bind(DrawerPage.DrawerLengthProperty, source.GetObservable(Layoutable.WidthProperty));
        Drawer.GetLayouts(panel).Add(new DrawerLayout { IsResizable = true });
        f.Shell.Drawers.Add(panel);
        f.Resize(390);
        var grip = panel.GetVisualDescendants().OfType<Thumb>().Single(t => t.IsEffectivelyVisible);
        var position = grip.TranslatePoint(default, panel)!.Value.X;

        // Act
        source.Width = 210;
        f.Resize(390);

        // Assert
        position.Should().BeLessThan(390);
        panel.DrawerLength.Should().Be(210);
    }

    [AvaloniaFact]
    public async Task Drag_ChangingRuleDuringCapture_DoesNotResizeNewRule()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var panel = new DrawerPage { Drawer = "props", IsOpen = true };
        Drawer.GetLayouts(panel).Add(new DrawerLayout
            { Placement = DrawerPlacement.Left, Length = 240, IsResizable = true });
        Drawer.GetLayouts(panel).Add(new DrawerLayout
            { MinWidth = 720, Placement = DrawerPlacement.Right, Length = 320, IsResizable = true });
        f.Shell.Drawers.Add(panel);
        f.Resize(460);
        var thumb = panel.GetVisualDescendants().OfType<Thumb>().Single(t => t.IsEffectivelyVisible);
        var point = thumb.TranslatePoint(new Point(5, 80), f.Window)!.Value;

        // Act
        f.Window.MouseDown(point, MouseButton.Left);
        f.Resize(900);
        f.Window.MouseMove(point.WithX(point.X + 32));
        f.Window.MouseUp(point.WithX(point.X + 32), MouseButton.Left);

        // Assert
        panel.DrawerLength.Should().Be(320);
    }

    [AvaloniaFact]
    public async Task RemovedNativeTab_ReleasesTemplateAndSelectionStyles()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var view = new ShellNavigationView();
        var original = new FuncDataTemplate<string>((title, _) => new TextBlock { Text = title });
        var item = new TabItem { Header = "Part", HeaderTemplate = original };
        view.NavigationLayouts.Add(new NavigationLayout
        {
            ItemTemplate = new FuncDataTemplate<string>((title, _) => new TextBlock { Text = title + "!" })
        });
        view.Items.Add(item);
        f.Shell.Header = view;
        f.Resize(780);

        // Act
        view.Items.Remove(item);
        f.Resize(780);

        // Assert
        item.HeaderTemplate.Should().BeSameAs(original);
        item.Classes.Should().NotContain("shell-bar");
    }

    [AvaloniaFact]
    public async Task ClosingVeto_BackRejectsAndRemovingMenuReleasesTheOwner()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var menu = new ShellNavigationView { Menu = NavigationMenu.Drawer, ItemsSource = new[] { "Design", "Print" } };
        f.Shell.Header = menu;
        f.Resize(790);
        var drawer = menu.GetVisualDescendants().OfType<DrawerPage>().Single();
        drawer.Closing += (_, e) => e.Cancel = true;
        menu.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "PART_NavigationToggle")
            .RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        f.Resize(790);

        // Act
        var result = await f.Session.Navigation.GoBackAsync().WaitAsync(TimeSpan.FromSeconds(5));
        f.Shell.Header = null;
        f.Resize(790);

        // Assert
        f.Session.Navigation.CanGoBack.Should().BeFalse();
        result.Should().Be(NavigationResult.Rejected);
    }
}

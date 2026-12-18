namespace AppShell.Avalonia.Tests.Controls.Workspace;

using AwesomeAssertions;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Layout;
using global::Avalonia.Headless.XUnit;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Tests.Controls.Layouts;
using global::Avalonia.Controls.Templates;
using global::Avalonia.Markup.Xaml.Styling;

public sealed class DrawerLayoutTests
{
    [AvaloniaTheory]
    [InlineData(465, DrawerPlacement.Bottom, 260, SplitViewDisplayMode.Overlay)]
    [InlineData(720, DrawerPlacement.Right, 292, SplitViewDisplayMode.Overlay)]
    [InlineData(1200, DrawerPlacement.Right, 292, SplitViewDisplayMode.Inline)]
    public async Task Resize_SelectsTheMatchingRule_UsingTheShellWidth(int width, DrawerPlacement side,
        double length, SplitViewDisplayMode mode)
    {
        // Arrange
        await using var f = new LayoutFixture();
        f.Shell.TabStripPlacement = Dock.Top;
        var panel = CreateInspector();
        f.Shell.Drawers.Add(panel);

        // Act
        f.Resize(width);

        // Assert
        panel.DrawerPlacement.Should().Be(side);
        panel.DrawerLength.Should().Be(length);
        panel.DisplayMode.Should().Be(mode);
        f.Main.Bounds.Width.Should().BeApproximately(mode == SplitViewDisplayMode.Inline ? width - length : width, 1);
    }

    [AvaloniaFact]
    public async Task Resize_DoesNotReopenClosedPanelOrReplaceEditor()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var panel = CreateInspector();
        panel.DrawerBreakpointLength = 1000;
        f.Shell.Drawers.Add(panel);
        f.Resize(1210);
        var editor = (TextBox)panel.Drawer!;
        panel.IsOpen = false;

        // Act
        f.Resize(540);
        f.Resize(1220);
        var stayedClosed = !panel.IsOpen;
        panel.IsOpen = true;
        f.Resize(1220);
        editor.Focus().Should().BeTrue();
        var detaches = 0;
        editor.DetachedFromVisualTree += (_, _) => detaches++;
        f.Resize(860);
        f.Resize(460);
        f.Resize(1210);

        // Assert
        stayedClosed.Should().BeTrue();
        panel.IsOpen.Should().BeTrue();
        panel.Drawer.Should().BeSameAs(editor);
        editor.Text.Should().Be("unsaved");
        editor.IsFocused.Should().BeTrue();
        detaches.Should().Be(0);
        panel.DrawerBreakpointLength.Should().Be(0);
        Drawer.GetLayouts(panel).Clear();
        panel.DrawerBreakpointLength.Should().Be(1000);
    }

    [AvaloniaFact]
    public async Task LengthOverride_PreservesBindingAndRestoresLatestValueOnRemoval()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var source = new Border { Width = 205 };
        var panel = CreateInspector();
        using var binding = panel.Bind(DrawerPage.DrawerLengthProperty, source.GetObservable(Layoutable.WidthProperty));
        f.Shell.Drawers.Add(panel);
        f.Resize(460);

        // Act
        source.Width = 331;
        var narrow = panel.DrawerLength;
        f.Resize(800);
        var wide = panel.DrawerLength;
        f.Resize(400);
        f.Shell.Drawers.Remove(panel);

        // Assert
        narrow.Should().Be(260);
        wide.Should().Be(331);
        panel.DrawerPlacement.Should().Be(DrawerPlacement.Left);
        panel.DrawerLength.Should().Be(331);
        source.Width = 302;
        panel.DrawerLength.Should().Be(302);
    }

    [AvaloniaFact]
    public async Task Rules_ConfigureAfterMount_UpdateAndDisableWithoutChangingOpenState()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var drawer = new DrawerPage { Drawer = "tools", DrawerLength = 210, IsOpen = true };
        f.Shell.Drawers.Add(drawer);
        f.Resize(650);
        var rules = Drawer.GetLayouts(drawer);

        // Act
        rules.Add(new DrawerLayout { MinWidth = 640, Length = 220 });
        rules.Add(new DrawerLayout { MinWidth = 640, Length = 280 });
        var latest = drawer.DrawerLength;
        f.Shell.IsAdaptive = false;
        var disabled = drawer.DrawerLength;
        f.Shell.IsAdaptive = true;
        rules.RemoveAt(1);

        // Assert
        latest.Should().Be(280);
        disabled.Should().Be(210);
        drawer.DrawerLength.Should().Be(220);
        drawer.IsOpen.Should().BeTrue();
        rules.Clear();
        drawer.DrawerLength.Should().Be(210);
    }

    [AvaloniaFact]
    public async Task CompiledXaml_AdaptsToItsLocalContainer()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var uri = new Uri("avares://AppShell.Avalonia.Tests/Controls/Workspace/Workspace.axaml");
        var template = (IDataTemplate)new ResourceInclude(uri) { Source = uri }.Loaded["Inspector"]!;
        var panel = (DrawerPage)template.Build(null)!;
        panel.Width = 430;
        panel.Content = new Border();
        ((ContentPage)f.Main.CurrentPage!).Content = new Grid { Children = { panel } };

        // Act
        f.Resize(1200);

        // Assert
        Drawer.GetLayouts(panel).Should().HaveCount(3);
        panel.DrawerPlacement.Should().Be(DrawerPlacement.Bottom);
        panel.DrawerLength.Should().Be(160);
    }

    private static DrawerPage CreateInspector()
    {
        var panel = new DrawerPage { DrawerLength = 292, Drawer = new TextBox { Text = "unsaved" }, IsOpen = true };
        var rules = Drawer.GetLayouts(panel);
        rules.Add(new DrawerLayout
        {
            MinWidth = 1200, Placement = DrawerPlacement.Right, LayoutBehavior = DrawerLayoutBehavior.Split,
            IsResizable = true
        });
        rules.Add(new DrawerLayout { Placement = DrawerPlacement.Bottom, Length = 260 });
        rules.Add(new DrawerLayout { MinWidth = 720, Placement = DrawerPlacement.Right, IsFloating = true });
        return panel;
    }
}

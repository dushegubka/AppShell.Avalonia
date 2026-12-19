namespace AppShell.Avalonia.Tests.Controls.Drawers;

using AwesomeAssertions;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Templates;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Markup.Xaml.Styling;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Tests.Controls.Layouts;

public sealed class DrawerBackdropLayoutTests
{
    [AvaloniaFact]
    public async Task Width_CompiledLayoutOverridesOnlyItsOwnRange_KeepingTheOpenEditor()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var uri = new Uri("avares://AppShell.Avalonia.Tests/Controls/Drawers/Workspace.axaml");
        var template = (IDataTemplate)new ResourceInclude(uri) { Source = uri }.Loaded["Shaded"]!;
        var panel = (DrawerPage)template.Build(null)!;
        f.Shell.Drawers.Add(panel);
        f.Resize(719);
        var editor = panel.Drawer;
        var narrow = Drawer.GetBackdropScope(panel);

        // Act
        f.Resize(720);
        var wide = Drawer.GetBackdropScope(panel);
        f.Resize(719);
        var restored = Drawer.GetBackdropScope(panel);
        f.Shell.IsAdaptive = false;

        // Assert
        narrow.Should().Be(DrawerBackdropScope.Shell);
        wide.Should().Be(DrawerBackdropScope.Content);
        restored.Should().Be(DrawerBackdropScope.Shell);
        Drawer.GetBackdropScope(panel).Should().Be(DrawerBackdropScope.Content);
        panel.IsOpen.Should().BeTrue();
        panel.Drawer.Should().BeSameAs(editor);
    }

    [AvaloniaFact]
    public async Task RemovingRules_ExposesLatestBoundScope_AndKeepsListening()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var source = new DrawerPage();
        var panel = new DrawerPage { IsOpen = true };
        using var binding =
            panel.Bind(Drawer.BackdropScopeProperty, source.GetObservable(Drawer.BackdropScopeProperty));
        var layouts = Drawer.GetLayouts(panel);
        layouts.Add(new DrawerLayout { BackdropScope = DrawerBackdropScope.Content });
        f.Shell.Drawers.Add(panel);
        f.Resize(840);

        // Act
        Drawer.SetBackdropScope(source, DrawerBackdropScope.Shell);
        var overridden = Drawer.GetBackdropScope(panel);
        layouts.Clear();
        var revealed = Drawer.GetBackdropScope(panel);
        Drawer.SetBackdropScope(source, DrawerBackdropScope.Content);

        // Assert
        overridden.Should().Be(DrawerBackdropScope.Content);
        revealed.Should().Be(DrawerBackdropScope.Shell);
        Drawer.GetBackdropScope(panel).Should().Be(DrawerBackdropScope.Content);
    }
}

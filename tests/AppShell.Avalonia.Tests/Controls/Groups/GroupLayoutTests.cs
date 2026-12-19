namespace AppShell.Avalonia.Tests.Controls.Groups;

using AwesomeAssertions;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Templates;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Markup.Xaml.Styling;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Tests.Controls.Layouts;

public sealed class GroupLayoutTests
{
    [AvaloniaFact]
    public async Task CompiledRules_ChangeMenuAndGroupTemplatesWithoutRebuildingThePage()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var uri = new Uri("avares://AppShell.Avalonia.Tests/Controls/Groups/Grouped.axaml");
        var template = (IDataTemplate)new ResourceInclude(uri) { Source = uri }.Loaded["Workspace"]!;
        var shell = (AppShell)template.Build(null)!;
        f.Window.Content = new Border { Child = shell };
        f.Window.Show();
        shell.Width = 600;
        f.Window.UpdateLayout();
        var first = shell.SelectedSection!;
        var page = first.CurrentPage;
        var tree = shell.NavigationTree;

        // Act
        var narrow = shell.GetVisualDescendants().OfType<TextBlock>().Any(x => x.Text == "Root template");
        shell.Width = 800;
        f.Window.UpdateLayout();
        var inline = shell.GetVisualDescendants().OfType<TreeView>().Any(x => x.IsEffectivelyVisible);
        var wide = shell.GetVisualDescendants().OfType<TextBlock>().Any(x => x.Text == "Wide template");
        shell.Width = 1000;
        f.Window.UpdateLayout();

        // Assert
        narrow.Should().BeTrue();
        inline.Should().BeTrue();
        wide.Should().BeTrue();
        shell.NavigationTree.Should().BeSameAs(tree);
        shell.SelectedSection.Should().BeSameAs(first);
        first.CurrentPage.Should().BeSameAs(page);
        shell.ContainerFromIndex(0).Should().BeAssignableTo<TabItem>();
        shell.GetVisualDescendants().OfType<TreeView>().Should().BeEmpty();
    }
}

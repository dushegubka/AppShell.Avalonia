namespace AppShell.Avalonia.Tests.Controls.Layouts;

using AwesomeAssertions;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Templates;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Input;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Controls.Sections;
using global::AppShell.Avalonia.Tests.Navigation.Pages.Support;

public sealed class NavigationTransitionTests
{
    [AvaloniaFact]
    public async Task ChangingEdge_RestoresKeyboardFocusOnTheActiveTab()
    {
        // Arrange
        await using var f = new LayoutFixture();
        Configure(f.Shell);
        f.Resize(460);
        var selected = f.Shell.ContainerFromIndex(0)!;
        selected.Focus(NavigationMethod.Tab).Should().BeTrue();

        // Act
        f.Resize(840);

        // Assert
        f.Window.FocusManager.GetFocusedElement().Should().BeSameAs(selected);
    }

    [AvaloniaFact]
    public async Task HeaderRefresh_PreservesTheIndividualSectionTemplate()
    {
        // Arrange
        await using var f = new LayoutFixture();
        Configure(f.Shell);
        var built = 0;
        var template = new FuncDataTemplate<ShellSection>((section, _) =>
        {
            built++;
            return new TextBlock { Text = section.Id };
        });
        f.Shell.ContainerPrepared += (_, args) =>
        {
            if (args.Index == 0)
            {
                ((TabItem)args.Container).ContentTemplate = template;
            }
        };
        f.Resize(460);

        // Act
        f.Resize(940);
        f.Resize(490);

        // Assert
        f.Shell.GetVisualDescendants().OfType<TextBlock>().Should().Contain(b => b.Text == "mail");
        built.Should().Be(1);
    }

    [AvaloniaFact]
    public async Task SectionChanges_KeepTransitionDirection_ResizeDoesNotAnimate()
    {
        // Arrange
        await using var f = new LayoutFixture();
        Configure(f.Shell);
        f.Resize(440);
        var transition = new RecordingTransition();
        f.Shell.PageTransition = transition;

        // Act
        f.Shell.SelectedIndex = 1;
        f.Resize(440);
        f.Resize(860);
        f.Shell.SelectedIndex = 0;
        f.Resize(860);

        // Assert
        transition.Directions.Should().Equal(true, false);
        f.Main.IsAttachedToVisualTree().Should().BeTrue();
    }

    private static void Configure(AppShell shell)
    {
        shell.NavigationLayouts.Add(new NavigationLayout());
        shell.NavigationLayouts.Add(new NavigationLayout
        {
            MinWidth = 720, Menu = NavigationMenu.Rail, Placement = Dock.Left
        });
    }
}

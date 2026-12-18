namespace AppShell.Avalonia.Tests.Controls.Layouts;

using AwesomeAssertions;
using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;

public sealed class NavigationLayoutTests
{
    [AvaloniaTheory]
    [InlineData(319, Dock.Bottom, NavigationMenu.Bar)]
    [InlineData(320, Dock.Right, NavigationMenu.Drawer)]
    [InlineData(639, Dock.Right, NavigationMenu.Drawer)]
    [InlineData(640, Dock.Top, NavigationMenu.Tabs)]
    [InlineData(800, Dock.Right, NavigationMenu.Rail)]
    [InlineData(1200, Dock.Left, NavigationMenu.Sidebar)]
    public async Task Resize_UsesLargestInclusiveThresholdWithinTheShell(int width, Dock side, NavigationMenu menu)
    {
        // Arrange
        await using var f = new LayoutFixture();
        Configure(f.Shell);

        // Act
        f.Resize(width);

        // Assert
        f.Shell.TabStripPlacement.Should().Be(side);
        f.Shell.NavigationMenu.Should().Be(menu);
        f.Shell.IsNavigationFloating.Should().Be(menu == NavigationMenu.Rail);
    }

    [AvaloniaFact]
    public async Task Resize_AllModes_KeepTheActivePageAttachedAndPreserveBothStacks()
    {
        // Arrange
        await using var f = new LayoutFixture();
        Configure(f.Shell);
        f.Resize(1100);
        var editor = new TextBox { Text = "draft" };
        var detail = new ContentPage { Content = editor };
        var outside = new ContentPage();
        await f.Other.PushAsync(outside).WaitAsync(TimeSpan.FromSeconds(5));
        await f.Session.Navigation.PushAsync(new ShellPageRequest(detail)).WaitAsync(TimeSpan.FromSeconds(5));
        f.Resize(1100);
        editor.IsAttachedToVisualTree().Should().BeTrue();
        var detached = 0;
        var changes = 0;
        detail.DetachedFromVisualTree += (_, _) => detached++;
        f.Session.Navigation.Changed += (_, _) => changes++;

        // Act
        for (var i = 0; i < 10; i++)
        {
            f.Resize(310);
            f.Resize(420);
            f.Resize(680);
            f.Resize(900);
            f.Resize(1280);
        }

        // Assert
        detached.Should().Be(0);
        changes.Should().Be(0);
        f.Shell.SelectedSection.Should().BeSameAs(f.Main);
        f.Main.CurrentPage.Should().BeSameAs(detail);
        f.Main.StackDepth.Should().Be(2);
        f.Other.CurrentPage.Should().BeSameAs(outside);
        editor.IsAttachedToVisualTree().Should().BeTrue();
        editor.Text.Should().Be("draft");
    }

    [AvaloniaFact]
    public async Task Layouts_ClearingOrDisabling_RestoresOriginalPlacementAndKeepsLocalValue()
    {
        // Arrange
        await using var f = new LayoutFixture();
        Configure(f.Shell);
        f.Shell.TabStripPlacement = Dock.Left;
        f.Resize(640);

        // Act
        var forced = f.Shell.TabStripPlacement;
        f.Shell.ClearValue(TabControl.TabStripPlacementProperty);
        var adaptive = f.Shell.TabStripPlacement;
        f.Shell.IsAdaptive = false;
        f.Resize(880);
        var disabled = f.Shell.TabStripPlacement;
        f.Shell.IsAdaptive = true;
        f.Shell.NavigationLayouts.Clear();

        // Assert
        forced.Should().Be(Dock.Left);
        adaptive.Should().Be(Dock.Top);
        disabled.Should().Be(Dock.Top);
        f.Shell.TabStripPlacement.Should().Be(Dock.Left);
        f.Shell.IsNavigationFloating.Should().BeFalse();
    }

    private static void Configure(AppShell shell)
    {
        shell.NavigationLayouts.Add(new NavigationLayout
            { MinWidth = 640, Placement = Dock.Top, Menu = NavigationMenu.Tabs });
        shell.NavigationLayouts.Add(new NavigationLayout { Placement = Dock.Bottom, Menu = NavigationMenu.Bar });
        shell.NavigationLayouts.Add(new NavigationLayout
            { MinWidth = 1200, Placement = Dock.Left, Menu = NavigationMenu.Sidebar });
        shell.NavigationLayouts.Add(new NavigationLayout
            { MinWidth = 320, Placement = Dock.Right, Menu = NavigationMenu.Drawer });
        shell.NavigationLayouts.Add(new NavigationLayout
            { MinWidth = 800, Placement = Dock.Right, Menu = NavigationMenu.Rail, IsFloating = true });
    }
}

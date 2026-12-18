namespace AppShell.Avalonia.Tests.Controls.Drawers;

using AwesomeAssertions;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Tests.Controls.Layouts;
using global::Avalonia.Controls.Templates;
using global::Avalonia.Styling;

public sealed class DrawerLifetimeTests
{
    [AvaloniaFact]
    public async Task BeforeMount_DrawerMayBelongToOnlyOneWindow()
    {
        // Arrange
        await using var a = new LayoutFixture();
        var other = new AppShell();
        var drawer = new DrawerPage { Drawer = "shared", IsOpen = true };
        a.Shell.Drawers.Add(drawer);

        // Act
        Action steal = () => other.Drawers.Add(drawer);

        // Assert
        steal.Should().Throw<InvalidOperationException>();
        other.Drawers.Should().BeEmpty();
        a.Resize(810);
        a.Shell.Drawers.Clear();
        other.Drawers.Add(drawer);
        a.Window.Content = other;
        a.Resize(700);
        drawer.FindAncestorOfType<AppShell>().Should().BeSameAs(other);
    }

    [AvaloniaFact]
    public async Task Breakpoint_UsesAvailableWidth_AndSettlesWithoutReparenting()
    {
        // Arrange
        await using var f = new LayoutFixture();
        f.Shell.TabStripPlacement = Dock.Top;
        var drawer = new DrawerPage
        {
            Drawer = "tools", DrawerLength = 180, DrawerBreakpointLength = 600,
            DrawerLayoutBehavior = DrawerLayoutBehavior.Split
        };
        var changes = 0;
        drawer.PropertyChanged += (_, change) =>
        {
            // Stop a layout feedback loop even if a future regression keeps flipping modes.
            if (change.Property == DrawerPage.DisplayModeProperty && ++changes > 5)
            {
                drawer.DrawerBreakpointLength = 0;
            }
        };
        f.Shell.Drawers.Add(drawer);
        f.Resize(460);
        var detached = 0;
        drawer.DetachedFromVisualTree += (_, _) => detached++;

        // Act
        f.Resize(840);

        // Assert
        changes.Should().BeLessThan(5);
        drawer.IsOpen.Should().BeTrue();
        f.Main.Bounds.Width.Should().BeApproximately(660, 1);
        detached.Should().Be(0);
        f.Resize(420);
        f.Main.Bounds.Width.Should().BeApproximately(420, 1);
        drawer.IsOpen.Should().BeFalse();
    }

    [AvaloniaTheory]
    [InlineData(DrawerPlacement.Right)]
    [InlineData(DrawerPlacement.Top)]
    [InlineData(DrawerPlacement.Bottom)]
    public async Task Split_CustomDrawerTheme_ReservesOnlyTheDeclaredEdge(DrawerPlacement edge)
    {
        // Arrange
        await using var f = new LayoutFixture();
        f.Shell.TabStripPlacement = Dock.Top;
        f.Resize(820);
        var origin = f.Main.TranslatePoint(default, f.Shell)!.Value;
        var before = f.Main.Bounds.Size;
        var drawer = new DrawerPage
        {
            DrawerPlacement = edge, DrawerLength = 120, DrawerLayoutBehavior = DrawerLayoutBehavior.Split,
            Drawer = "tools", IsOpen = true, Theme = new ControlTheme(typeof(DrawerPage))
            {
                Setters =
                {
                    new Setter(global::Avalonia.Controls.Primitives.TemplatedControl.TemplateProperty,
                        new FuncControlTemplate<DrawerPage>((_, _) =>
                            new Border { Width = 120, Height = 120 }))
                }
            }
        };

        // Act
        f.Shell.Drawers.Add(drawer);
        f.Resize(820);

        // Assert
        var position = f.Main.TranslatePoint(default, f.Shell)!.Value;
        position.X.Should().BeApproximately(origin.X, 1);
        position.Y.Should().BeApproximately(origin.Y + (edge == DrawerPlacement.Top ? 120 : 0), 1);
        f.Main.Bounds.Width.Should().BeApproximately(before.Width - (edge == DrawerPlacement.Right ? 120 : 0), 1);
        f.Main.Bounds.Height.Should().BeApproximately(before.Height - (edge == DrawerPlacement.Right ? 0 : 120), 1);
    }
}

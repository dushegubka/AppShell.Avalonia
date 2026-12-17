namespace AppShell.Avalonia.Tests.Overlays.Sheets;

using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Templates;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.VisualTree;
using AwesomeAssertions;
using global::AppShell.Avalonia.Overlays.BottomSheets;
using global::AppShell.Avalonia.Overlays.Hosting;
using global::AppShell.Avalonia.Tests.Overlays.Sheets.Support;

public sealed class BottomSheetSizingTests
{
    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Content_TracksCustomTemplateIncludingChrome(bool scrollable)
    {
        // Arrange
        await using var fixture = new BottomSheetFixture();
        var body = new Border { Height = 50 };
        var surface = new Border
        {
            Padding = new Thickness(10),
            Child = scrollable ? new ScrollViewer { Content = body } : body
        };
        fixture.Host.BottomSheetTemplate = new FuncDataTemplate<OverlayPresentation>((_, _) => surface);
        fixture.Host.BottomSheetSizing = BottomSheetSizing.Content;
        fixture.Host.MaxBottomSheetHeight = 300;

        // Act
        var shown = fixture.Session.BottomSheets.ShowAsync<int, string>(1, static _ => new object());
        await fixture.LayoutAsync();

        // Assert
        fixture.Drawer.DrawerLength.Should().BeApproximately(70, 1);
        var pane = surface.GetVisualAncestors().OfType<Panel>().Single(panel =>
            panel.Name == "PART_PaneRoot" && panel.TemplatedParent is SplitView);
        pane.Transitions = null;
        await fixture.LayoutAsync();
        surface.Bounds.Height.Should().BeApproximately(70, 1);

        body.Height = 210;
        await fixture.LayoutAsync();
        fixture.Drawer.DrawerLength.Should().BeApproximately(230, 1);
        surface.Bounds.Height.Should().BeApproximately(230, 1);

        body.Height = 600;
        await fixture.LayoutAsync();
        fixture.Drawer.DrawerLength.Should().BeApproximately(300, 1);
        fixture.Host.MaxBottomSheetHeight = 180;
        await fixture.LayoutAsync();
        fixture.Drawer.DrawerLength.Should().BeApproximately(180, 1);
        surface.Bounds.Height.Should().BeApproximately(180, 1);
        if (surface.Child is ScrollViewer viewer)
        {
            viewer.Viewport.Height.Should().BeApproximately(160, 1);
            viewer.Extent.Height.Should().BeGreaterThan(viewer.Viewport.Height);
        }

        fixture.Host.MaxBottomSheetHeight = 320;
        await fixture.LayoutAsync();
        fixture.Drawer.DrawerLength.Should().BeApproximately(320, 1);

        fixture.Window.Height = 200;
        await fixture.LayoutAsync();
        fixture.Drawer.DrawerLength.Should().BeApproximately(200, 1);
        fixture.Window.Height = 400;
        await fixture.LayoutAsync();
        fixture.Drawer.DrawerLength.Should().BeApproximately(320, 1);

        body.Height = 30;
        await fixture.LayoutAsync();
        fixture.Drawer.DrawerLength.Should().BeApproximately(50, 1);
        shown.IsCompleted.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task Content_UpdatesWhenTheTemplateOrSizingModeChanges()
    {
        // Arrange
        await using var fixture = new BottomSheetFixture();
        var body = new Border { Height = 96 };
        fixture.Host.BottomSheetTemplate = new FuncDataTemplate<OverlayPresentation>((_, _) => body);
        var shown = fixture.Session.BottomSheets.ShowAsync<int, string>(1, static _ => new object());
        await fixture.LayoutAsync();
        var fixedLength = fixture.Drawer.DrawerLength;
        fixedLength.Should().BeGreaterThan(0);

        // Act
        fixture.Host.BottomSheetSizing = BottomSheetSizing.Content;
        await fixture.LayoutAsync();

        // Assert
        fixture.Drawer.DrawerLength.Should().BeApproximately(96, 1);
        fixture.Host.BottomSheetTemplate = new FuncDataTemplate<OverlayPresentation>(static (_, _) =>
            new StackPanel { Children = { new Border { Height = 90 }, new Border { Height = 60 } } });
        await fixture.LayoutAsync();
        fixture.Drawer.DrawerLength.Should().BeApproximately(150, 1);
        body.Height = 250;
        fixture.Host.BottomSheetSizing = BottomSheetSizing.Fixed;
        await fixture.LayoutAsync();
        fixture.Drawer.DrawerLength.Should().BeApproximately(fixedLength, 1);
        fixture.Host.BottomSheetSizing = BottomSheetSizing.Content;
        await fixture.LayoutAsync();
        fixture.Drawer.DrawerLength.Should().BeApproximately(150, 1);
        shown.IsCompleted.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task Content_DoesNotOverrideExplicitDetents()
    {
        // Arrange
        await using var fixture = new BottomSheetFixture();
        fixture.Host.BottomSheetSizing = BottomSheetSizing.Content;
        fixture.Host.MaxBottomSheetHeight = 75;
        fixture.Host.BottomSheetTemplate = new FuncDataTemplate<OverlayPresentation>(static (_, _) =>
            new Border { Height = 50 });

        // Act
        var shown = fixture.Session.BottomSheets.ShowAsync<int, string>(1, static _ => new object(),
            new BottomSheetDetents([0.5, 0.8]));
        await fixture.LayoutAsync();

        // Assert
        fixture.Drawer.DrawerLength.Should().BeApproximately(fixture.Drawer.Bounds.Height * 0.5, 1);
        (await fixture.Session.BottomSheets.TrySetCurrentDetentAsync(1)).Should().BeTrue();
        await fixture.LayoutAsync();
        fixture.Drawer.DrawerLength.Should().BeApproximately(fixture.Drawer.Bounds.Height * 0.8, 1);
        shown.IsCompleted.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task Content_UsesTheCustomHostDrawerAndIgnoresThePreviousSheet()
    {
        // Arrange
        await using var fixture = new BottomSheetFixture();
        fixture.Host.BottomSheetSizing = BottomSheetSizing.Content;
        fixture.Host.Template = new FuncControlTemplate<AppShellOverlayHost>((_, scope) =>
        {
            var drawer = new DrawerPage
            {
                Name = "PART_BottomSheetDrawer",
                DrawerPlacement = DrawerPlacement.Bottom,
                DrawerTemplate = new FuncDataTemplate<OverlayPresentation>(static (sheet, _) =>
                    new Border { Padding = new Thickness(8), Child = (Control)sheet.Content })
            };
            scope.Register(drawer.Name, drawer);
            return drawer;
        });
        await fixture.LayoutAsync();
        var body = new Border { Height = 110 };
        var first = fixture.Session.BottomSheets.ShowAsync<int, string>(1, _ => body);
        var second = fixture.Session.BottomSheets.ShowAsync<int, string>(2, static _ => new Border { Height = 45 });
        await fixture.LayoutAsync();
        fixture.Drawer.DrawerLength.Should().BeApproximately(126, 1);

        // Act
        body.Height = 260;
        fixture.Window.UpdateLayout();
        await fixture.Session.Navigation.GoBackAsync();
        await first.WaitAsync(TimeSpan.FromSeconds(5));
        await fixture.LayoutAsync();

        // Assert
        fixture.Drawer.DrawerLength.Should().BeApproximately(61, 1);
        second.IsCompleted.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task Content_AccountsForSeparateDrawerHeaderAndFooter()
    {
        // Arrange
        await using var fixture = new BottomSheetFixture();
        fixture.Host.BottomSheetSizing = BottomSheetSizing.Content;
        fixture.Host.MaxBottomSheetHeight = 250;
        var header = new Border { Height = 40 };
        var body = new Border { Height = 50 };
        fixture.Host.BottomSheetTemplate = new FuncDataTemplate<OverlayPresentation>((_, _) => body);
        await fixture.LayoutAsync();
        fixture.Drawer.DrawerHeader = header;
        fixture.Drawer.DrawerFooter = new Border { Height = 15 };

        // Act
        var shown = fixture.Session.BottomSheets.ShowAsync<int, string>(1, static _ => new object());
        await fixture.LayoutAsync();

        // Assert
        fixture.Drawer.DrawerLength.Should().BeApproximately(105, 1);
        header.Height = 65;
        await fixture.LayoutAsync();
        fixture.Drawer.DrawerLength.Should().BeApproximately(130, 1);
        fixture.Drawer.DrawerHeaderTemplate =
            new FuncDataTemplate<int>(static (height, _) => new Border { Height = height });
        fixture.Drawer.DrawerHeader = 25;
        await fixture.LayoutAsync();
        fixture.Drawer.DrawerLength.Should().BeApproximately(90, 1);
        body.Height = 400;
        await fixture.LayoutAsync();
        fixture.Drawer.DrawerLength.Should().BeApproximately(250, 1);
        shown.IsCompleted.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task Content_RecoversWhenTheWholeTemplateIsHiddenAndShown()
    {
        // Arrange
        await using var fixture = new BottomSheetFixture();
        fixture.Host.BottomSheetSizing = BottomSheetSizing.Content;
        var body = new Border { Height = 115 };
        fixture.Host.BottomSheetTemplate = new FuncDataTemplate<OverlayPresentation>((_, _) => body);
        var shown = fixture.Session.BottomSheets.ShowAsync<int, string>(1, static _ => new object());
        await fixture.LayoutAsync();
        fixture.Drawer.DrawerLength.Should().BeApproximately(115, 1);

        // Act
        body.IsVisible = false;
        await fixture.LayoutAsync();

        // Assert
        fixture.Drawer.DrawerLength.Should().Be(0);
        body.IsVisible = true;
        await fixture.LayoutAsync();
        fixture.Drawer.DrawerLength.Should().BeApproximately(115, 1);
        shown.IsCompleted.Should().BeFalse();
    }
}

namespace AppShell.Avalonia.Tests.Overlays.Sheets;

using System.Reflection;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Metadata;
using global::Avalonia.Controls.Presenters;
using global::Avalonia.Controls.Templates;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.VisualTree;
using AwesomeAssertions;
using global::AppShell.Avalonia.Overlays.BottomSheets;
using global::AppShell.Avalonia.Overlays.Hosting;
using global::AppShell.Avalonia.Tests.Overlays.Sheets.Support;

public sealed class BottomSheetTemplateTests
{
    [Fact]
    public void OverlayTemplate_AdvertisesTheOptionalPartsNeededByCustomThemes()
    {
        // Arrange
        var type = typeof(AppShellOverlayHost);

        // Act
        var parts = type.GetCustomAttributes<TemplatePartAttribute>().ToArray();

        // Assert
        parts.Should().ContainSingle(x => x.Name == "PART_BottomSheetDrawer" &&
                                          x.Type == typeof(DrawerPage) && !x.IsRequired);
        parts.Should().ContainSingle(x => x.Name == "PART_ParentDialogPresenter" &&
                                          x.Type == typeof(ContentPresenter) && !x.IsRequired);
    }

    [AvaloniaFact]
    public async Task ChangingSizing_DoesNotBuildTheUserTemplateWithNull()
    {
        // Arrange
        await using var fixture = new BottomSheetFixture();
        var nullBuilds = 0;
        fixture.Host.BottomSheetSizing = BottomSheetSizing.Content;
        fixture.Host.BottomSheetTemplate = new FuncDataTemplate(static _ => true, (data, _) =>
        {
            if (data is null)
            {
                nullBuilds++;
            }

            return new Border { Height = 50 };
        });
        var shown = fixture.Session.BottomSheets.ShowAsync<int, string>(1, static _ => new object());
        await fixture.LayoutAsync();
        var before = nullBuilds;

        // Act
        fixture.Host.BottomSheetSizing = BottomSheetSizing.Fixed;
        await fixture.LayoutAsync();

        // Assert
        nullBuilds.Should().Be(before);
        shown.IsCompleted.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task CustomTemplate_ReusesTheSameControlsAcrossModeChanges()
    {
        // Arrange
        await using var fixture = new BottomSheetFixture();
        var body = new TextBox { Text = "Draft", Height = 80 };
        var header = new Border { Height = 25 };
        var template = new FuncDataTemplate<OverlayPresentation>((_, _) => body);
        fixture.Host.BottomSheetTemplate = template;
        fixture.Host.BottomSheetSizing = BottomSheetSizing.Content;
        await fixture.LayoutAsync();
        fixture.Drawer.DrawerHeader = header;
        var shown = fixture.Session.BottomSheets.ShowAsync<int, string>(1, static _ => new object());
        await fixture.LayoutAsync();
        fixture.Drawer.DrawerLength.Should().BeApproximately(105, 1);

        // Act
        fixture.Host.BottomSheetSizing = BottomSheetSizing.Fixed;
        await fixture.LayoutAsync();

        // Assert
        fixture.Drawer.DrawerTemplate.Should().BeSameAs(template);
        body.IsAttachedToVisualTree().Should().BeTrue();
        header.IsAttachedToVisualTree().Should().BeTrue();
        fixture.Host.BottomSheetSizing = BottomSheetSizing.Content;
        await fixture.LayoutAsync();
        fixture.Drawer.DrawerLength.Should().BeApproximately(105, 1);
        fixture.Host.BottomSheetTemplate = new FuncDataTemplate<OverlayPresentation>((_, _) => body);
        await fixture.LayoutAsync();
        body.Text.Should().Be("Draft");
        body.IsAttachedToVisualTree().Should().BeTrue();
        await fixture.Session.Navigation.GoBackAsync();
        await shown.WaitAsync(TimeSpan.FromSeconds(5));
        var reopened = fixture.Session.BottomSheets.ShowAsync<int, string>(2, static _ => new object());
        await fixture.LayoutAsync();
        fixture.Drawer.DrawerLength.Should().BeApproximately(105, 1);
        body.IsAttachedToVisualTree().Should().BeTrue();
        header.IsAttachedToVisualTree().Should().BeTrue();

        fixture.Host.Template = null;
        fixture.Host.ApplyTemplate();
        await reopened.WaitAsync(TimeSpan.FromSeconds(5));
        await fixture.LayoutAsync();
        body.GetVisualParent().Should().BeNull();
    }

    [AvaloniaTheory]
    [InlineData(BottomSheetSizing.Fixed)]
    [InlineData(BottomSheetSizing.Content)]
    public async Task ExplicitHeight_PreservesTheDrawerTemplate(BottomSheetSizing sizing)
    {
        // Arrange
        await using var fixture = new BottomSheetFixture();
        var template = new FuncDataTemplate<OverlayPresentation>(static (_, _) => new Border { Height = 50 });
        fixture.Host.BottomSheetTemplate = template;
        fixture.Host.BottomSheetSizing = sizing;

        // Act
        var shown = sizing == BottomSheetSizing.Fixed
            ? fixture.Session.BottomSheets.ShowAsync<int, string>(1, static _ => new object())
            : fixture.Session.BottomSheets.ShowAsync<int, string>(1, static _ => new object(),
                new BottomSheetDetents([0.5, 0.8]));
        await fixture.LayoutAsync();

        // Assert
        fixture.Drawer.DrawerTemplate.Should().BeSameAs(template);
        shown.IsCompleted.Should().BeFalse();
    }
}

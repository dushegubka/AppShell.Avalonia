namespace AppShell.Avalonia.Tests.Overlays.Sheets;

using AwesomeAssertions;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Controls;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Overlays.Results;
using global::AppShell.Avalonia.Tests.Overlays.Registration.Support;
using Microsoft.Extensions.DependencyInjection;

public sealed class SheetReleaseTests
{
    private static readonly TimeSpan _timeout = TimeSpan.FromSeconds(5);

    [AvaloniaFact]
    public async Task Closing_WhenPaneKeepsHeight_DetachesAndReleasesScope()
    {
        // Arrange
        var probe = new OverlayProbe();
        await using var services = new ServiceCollection().AddSingleton(probe).AddScoped<PickerDependency>()
            .AddAppShell().BuildServiceProvider(validateScopes: true);
        await using var f = new GeneratedOverlayFixture(services);
        var pending = f.Session.BottomSheets.ShowAsync(AppShellOverlays.NumberPicker, 42);
        var picker = await probe.Opened.Reader.ReadAsync().AsTask().WaitAsync(_timeout);
        await f.LayoutAsync();
        var pane = f.Host.GetVisualDescendants().OfType<Panel>()
            .Single(child => child.Name == "PART_PaneRoot" && child.TemplatedParent is SplitView);
        pane.MinHeight = 120;
        await f.LayoutAsync();

        // Act
        picker.Accept();
        await f.LayoutAsync();

        // Assert
        (await pending.WaitAsync(_timeout)).Should().Be(new OverlayResult<string>.Completed("42"));
        f.Host.HasModal.Should().BeFalse();
        picker.Dependency.IsDisposed.Should().BeTrue();
    }
}

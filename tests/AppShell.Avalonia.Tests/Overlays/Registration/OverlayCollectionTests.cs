namespace AppShell.Avalonia.Tests.Overlays.Registration;

using global::Avalonia.Headless.XUnit;
using AwesomeAssertions;
using Microsoft.Extensions.DependencyInjection;
using global::AppShell.Avalonia.Overlays.Results;
using global::AppShell.Avalonia.Tests.Lifetimes;
using global::AppShell.Avalonia.Tests.Overlays.Registration.Support;

public sealed class OverlayCollectionTests
{
    private static readonly TimeSpan _timeout = TimeSpan.FromSeconds(8);

    [AvaloniaTheory]
    [InlineData(GeneratedOverlaySurface.Dialog)]
    [InlineData(GeneratedOverlaySurface.BottomSheet)]
    [InlineData(GeneratedOverlaySurface.Popup)]
    [InlineData(GeneratedOverlaySurface.Toast)]
    public async Task Complete_RegisteredForm_ReleasesViewModelAndScopeWhileHostRemainsOpen(
        GeneratedOverlaySurface surface)
    {
        // Arrange
        var probe = new CollectionProbe();
        var opened = new OverlayProbe();
        await using var services = new ServiceCollection()
            .AddSingleton(opened)
            .AddScoped<PickerDependency>()
            .AddScoped(provider =>
            {
                var model = provider.GetRequiredService<NumberPickerModel>();
                var view = new NumberPickerView(model);
                probe.Watch(provider);
                probe.Watch(view);
                probe.Watch(model);
                probe.Watch(model.Dependency);
                probe.Watch(model.Context);
                return view;
            })
            .AddAppShell()
            .BuildServiceProvider(true);
        await using var fixture = new GeneratedOverlayFixture(services);

        // Act
        for (var cycle = 0; cycle < 12; cycle++)
        {
            await ShowAndCompleteAsync(fixture, opened, surface).WaitAsync(_timeout);
        }

        // Assert
        await probe.VerifyReleasedAsync();
        fixture.Window.IsVisible.Should().BeTrue();
        fixture.Host.HasDialog.Should().BeFalse();
        fixture.Host.BottomSheet.Should().BeNull();
        fixture.Host.Toasts.Should().BeEmpty();
    }

    private static async Task ShowAndCompleteAsync(GeneratedOverlayFixture fixture, OverlayProbe opened,
        GeneratedOverlaySurface surface)
    {
        var session = fixture.Session;
        var target = AppShellOverlays.NumberPicker;
        var showing = surface switch
        {
            GeneratedOverlaySurface.Dialog => session.Dialogs.ShowAsync(target, 7),
            GeneratedOverlaySurface.BottomSheet => session.BottomSheets.ShowAsync(target, 7),
            GeneratedOverlaySurface.Popup => session.Popups.ShowAsync(fixture.Anchor, target, 7),
            GeneratedOverlaySurface.Toast => session.Toasts.ShowAsync(target, 7),
            _ => throw new ArgumentOutOfRangeException(nameof(surface))
        };
        using var limit = new CancellationTokenSource(_timeout);
        var model = await opened.Opened.Reader.ReadAsync(limit.Token);
        await fixture.LayoutAsync();
        model.Dependency.IsDisposed.Should().BeFalse();
        model.Accept();
        (await showing).Should().BeOfType<OverlayResult<string>.Completed>().Which.Value.Should().Be("7");
        model.Dependency.IsDisposed.Should().BeTrue();
        await fixture.LayoutAsync();
    }
}

namespace AppShell.Avalonia.Tests.Navigation.DeepLinks;

using AwesomeAssertions;
using Microsoft.Extensions.DependencyInjection;
using global::Avalonia.Headless.XUnit;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.DeepLinks;
using global::AppShell.Avalonia.Overlays.Modals;
using global::AppShell.Avalonia.Overlays.Popups;
using global::AppShell.Avalonia.Overlays.Results;
using global::AppShell.Avalonia.Tests.Overlays.Registration.Support;

public sealed class FormDeepLinkTests
{
    private static readonly Uri _picker = new("demo://pick/27");

    [AvaloniaTheory]
    [InlineData(GeneratedOverlaySurface.Dialog)]
    [InlineData(GeneratedOverlaySurface.Popup)]
    [InlineData(GeneratedOverlaySurface.BottomSheet)]
    public async Task Presentation_BelongsToTheOpeningWindowAndBackClosesOnlyThatForm(GeneratedOverlaySurface surface)
    {
        await using var services = CreateServices();
        await using var fixture = new GeneratedOverlayFixture(services);
        await using var other = new GeneratedOverlayFixture(services);
        var links = fixture.Links;
        if (surface == GeneratedOverlaySurface.Popup)
        {
            links.Present(AppShellOverlays.NumberPicker, fixture.Anchor);
        }
        else if (surface == GeneratedOverlaySurface.BottomSheet)
        {
            links.Present(AppShellOverlays.NumberPicker,
                new ModalPresentation.Adaptive(600, ModalPlacement.BottomSheet, ModalPlacement.Dialog));
        }

        var opening = links.OpenForResultAsync<string>(_picker);
        var model = await services.GetRequiredService<OverlayProbe>().Opened.Reader.ReadAsync().AsTask()
            .WaitAsync(TimeSpan.FromSeconds(5));
        await fixture.LayoutAsync();
        other.Host.HasModal.Should().BeFalse();
        model.Navigation.DeepLinks().Should().BeSameAs(links);
        model.Input.Should().Be(27);
        if (surface == GeneratedOverlaySurface.Dialog)
        {
            fixture.Host.Dialog.Should().NotBeNull();
        }
        else if (surface == GeneratedOverlaySurface.BottomSheet)
        {
            fixture.Host.BottomSheet.Should().NotBeNull();
        }

        (await fixture.Session.Navigation.GoBackAsync()).Should().Be(NavigationResult.Completed);
        var closed = await opening.WaitAsync(TimeSpan.FromSeconds(5));
        closed.Form.Should().BeOfType<OverlayResult<string>.Closed>();
        model.Dependency.IsDisposed.Should().BeTrue();
    }

    [AvaloniaFact]
    public async Task MissingAnchor_ReturnsExplicitFailureUnlessAdaptiveFallbackIsConfigured()
    {
        await using var services = CreateServices();
        await using var fixture = new GeneratedOverlayFixture(services);
        var missing = new PopupAnchorId("missing");
        var links = fixture.Links.Present(AppShellOverlays.NumberPicker, missing);
        var rejected = await links.OpenForResultAsync<string>(_picker).WaitAsync(TimeSpan.FromSeconds(5));
        rejected.Form.Should().Be(new OverlayResult<string>.Closed(OverlayDismissal.AnchorUnavailable));
        rejected.Opening.Navigation.Should().Be(NavigationResult.HostUnavailable);

        links.Present(AppShellOverlays.NumberPicker,
            new ModalPresentation.AnchoredAdaptive(missing, 300, ModalPlacement.Dialog, true));
        var opening = links.OpenAsync(_picker);
        await fixture.LayoutAsync();
        fixture.Host.Dialog.Should().NotBeNull();
        await fixture.Session.Navigation.GoBackAsync();
        (await opening.WaitAsync(TimeSpan.FromSeconds(5))).Should().Be(NavigationResult.Completed);
    }

    [AvaloniaFact]
    public async Task WrongResultType_DoesNotConstructTheForm()
    {
        await using var services = CreateServices();
        await using var fixture = new GeneratedOverlayFixture(services);
        var result = await fixture.Links.OpenForResultAsync<int>(_picker);
        result.Opening.Status.Should().Be(DeepLinkStatus.ResultTypeMismatch);
        services.GetRequiredService<OverlayProbe>().Opened.Reader.TryRead(out _).Should().BeFalse();
    }

    private static ServiceProvider CreateServices() => new ServiceCollection()
        .AddSingleton<OverlayProbe>()
        .AddScoped<PickerDependency>()
        .AddAppShellOverlays()
        .BuildServiceProvider(validateScopes: true);
}

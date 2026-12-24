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
    private static readonly TimeSpan _timeout = TimeSpan.FromSeconds(5);

    [Fact]
    public void TypedResult_CannotBeConstructedWithBothPayloads()
    {
        var type = typeof(DeepLinkResult<string>);
        type.GetConstructors().Should().NotContain(constructor => constructor.GetParameters().Length > 2);
        type.GetProperty(nameof(DeepLinkResult<string>.Page))!.SetMethod.Should().BeNull();
        type.GetProperty(nameof(DeepLinkResult<string>.Form))!.SetMethod.Should().BeNull();
    }

    [Fact]
    public void DefaultAnchor_IsRejectedWhenConfiguringPresentation()
    {
        var links = new ShellDeepLinks();
        Action configure = () => links.Present(AppShellOverlays.NumberPicker, default(PopupAnchorId));
        configure.Should().Throw<ArgumentException>().WithParameterName("anchor");
    }

    [AvaloniaTheory]
    [InlineData(0)]
    [InlineData(1)]
    public async Task FilledModalQueue_RejectsEveryLinkEntryPointWithoutCreatingForm(int limit)
    {
        await using var services = CreateServices();
        await using var fixture = new GeneratedOverlayFixture(services);
        fixture.Host.MaxPendingModals = limit;
        var probe = services.GetRequiredService<OverlayProbe>();
        var blocker = fixture.Session.Modals.ShowAsync(AppShellOverlays.NumberPicker, 1);
        var active = await probe.Opened.Reader.ReadAsync().AsTask().WaitAsync(_timeout);
        var waiting = limit == 1 ? fixture.Links.OpenForResultAsync<string>(_picker) : null;

        (await fixture.Links.OpenAsync(_picker).WaitAsync(_timeout)).Should().Be(NavigationResult.QueueFull);
        (await fixture.Links.OpenDetailedAsync(_picker).WaitAsync(_timeout)).Should()
            .Be(new DeepLinkResult(DeepLinkStatus.Rejected, NavigationResult.QueueFull));
        var rejected = await fixture.Links.OpenForResultAsync<string>(_picker).WaitAsync(_timeout);
        rejected.Opening.Should().Be(new DeepLinkResult(DeepLinkStatus.Rejected, NavigationResult.QueueFull));
        rejected.Form.Should().Be(new OverlayResult<string>.Closed(OverlayDismissal.QueueFull));
        probe.Opened.Reader.TryRead(out _).Should().BeFalse();

        active.Accept();
        await blocker.WaitAsync(_timeout);
        if (waiting is not null)
        {
            var admitted = await probe.Opened.Reader.ReadAsync().AsTask().WaitAsync(_timeout);
            admitted.Accept();
            var opened = await waiting.WaitAsync(_timeout);
            opened.Opening.Should().Be(new DeepLinkResult(DeepLinkStatus.Opened, NavigationResult.Completed));
            opened.Form.Should().Be(new OverlayResult<string>.Completed("27"));
        }
    }

    [AvaloniaFact]
    public async Task QueuedCancellationCancelsTheLinkWhileVisibleCancellationReturnsItsFormResult()
    {
        await using var services = CreateServices();
        await using var fixture = new GeneratedOverlayFixture(services);
        fixture.Host.MaxPendingModals = 1;
        var probe = services.GetRequiredService<OverlayProbe>();
        using var activeToken = new CancellationTokenSource();
        using var queuedToken = new CancellationTokenSource();
        var active = fixture.Links.OpenForResultAsync<string>(_picker, activeToken.Token);
        await probe.Opened.Reader.ReadAsync().AsTask().WaitAsync(_timeout);
        await fixture.LayoutAsync();
        fixture.Host.Dialog.Should().NotBeNull();
        var queued = fixture.Links.OpenForResultAsync<string>(_picker, queuedToken.Token);

        await queuedToken.CancelAsync();
        Func<Task> waitForQueued = () => queued.WaitAsync(_timeout);
        await waitForQueued.Should().ThrowAsync<OperationCanceledException>();
        queued.IsCanceled.Should().BeTrue();
        probe.Opened.Reader.TryRead(out _).Should().BeFalse();

        await activeToken.CancelAsync();
        var closed = await active.WaitAsync(_timeout);
        closed.Opening.Should().Be(new DeepLinkResult(DeepLinkStatus.Opened, NavigationResult.Completed));
        closed.Form.Should().Be(new OverlayResult<string>.Closed(OverlayDismissal.Cancelled));
    }

    [AvaloniaFact]
    public async Task HostClosureDistinguishesTheWaitingFormFromTheVisibleForm()
    {
        await using var services = CreateServices();
        await using var fixture = new GeneratedOverlayFixture(services);
        fixture.Host.MaxPendingModals = 1;
        var probe = services.GetRequiredService<OverlayProbe>();
        var displayed = fixture.Links.OpenForResultAsync<string>(_picker);
        await probe.Opened.Reader.ReadAsync().AsTask().WaitAsync(_timeout);
        await fixture.LayoutAsync();
        fixture.Host.Dialog.Should().NotBeNull();
        var waiting = fixture.Links.OpenForResultAsync<string>(_picker);
        await fixture.LayoutAsync();

        fixture.Window.Close();
        var closed = await displayed.WaitAsync(_timeout);
        closed.Opening.Should().Be(new DeepLinkResult(DeepLinkStatus.Opened, NavigationResult.Completed));
        closed.Form.Should().Be(new OverlayResult<string>.Closed(OverlayDismissal.HostClosed));
        var refused = await waiting.WaitAsync(_timeout);
        refused.Opening.Should().Be(new DeepLinkResult(DeepLinkStatus.Unavailable, NavigationResult.HostUnavailable));
        refused.Form.Should().Be(new OverlayResult<string>.Closed(OverlayDismissal.HostClosed));
        probe.Opened.Reader.TryRead(out _).Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task UnspecifiedPresentation_UsesTheOpeningWindowDefaultAndWaitsForClosure()
    {
        await using var dialogServices = CreateServices();
        await using var sheetServices = CreateServices(ModalPresentation.BottomSheet);
        await using var dialog = new GeneratedOverlayFixture(dialogServices);
        await using var sheet = new GeneratedOverlayFixture(sheetServices);
        var dialogOpening = dialog.Links.OpenAsync(_picker);
        var sheetOpening = sheet.Links.OpenDetailedAsync(_picker);
        var dialogForm = await dialogServices.GetRequiredService<OverlayProbe>().Opened.Reader.ReadAsync().AsTask()
            .WaitAsync(_timeout);
        var sheetForm = await sheetServices.GetRequiredService<OverlayProbe>().Opened.Reader.ReadAsync().AsTask()
            .WaitAsync(_timeout);
        await dialog.LayoutAsync();
        await sheet.LayoutAsync();

        dialog.Host.Dialog.Should().NotBeNull();
        sheet.Host.BottomSheet.Should().NotBeNull();
        dialogOpening.IsCompleted.Should().BeFalse();
        sheetOpening.IsCompleted.Should().BeFalse();

        dialogForm.Accept();
        sheetForm.Accept();
        (await dialogOpening.WaitAsync(_timeout)).Should().Be(NavigationResult.Completed);
        (await sheetOpening.WaitAsync(_timeout)).Should()
            .Be(new DeepLinkResult(DeepLinkStatus.Opened, NavigationResult.Completed));
    }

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
        var viewModel = await services.GetRequiredService<OverlayProbe>().Opened.Reader.ReadAsync().AsTask()
            .WaitAsync(TimeSpan.FromSeconds(5));
        await fixture.LayoutAsync();
        other.Host.HasModal.Should().BeFalse();
        viewModel.Navigation.Links.Should().BeSameAs(links);
        viewModel.Input.Should().Be(27);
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
        closed.Opening.Should().Be(new DeepLinkResult(DeepLinkStatus.Opened, NavigationResult.Completed));
        closed.Form.Should().BeOfType<OverlayResult<string>.Closed>();
        viewModel.Dependency.IsDisposed.Should().BeTrue();
    }

    [AvaloniaFact]
    public async Task RemovedAnchor_ReturnsExplicitFailureUnlessAdaptiveFallbackIsConfigured()
    {
        await using var services = CreateServices();
        await using var fixture = new GeneratedOverlayFixture(services);
        var missing = fixture.Anchor;
        var links = fixture.Links.Present(AppShellOverlays.NumberPicker, missing);
        fixture.Host.Content = null;
        await fixture.LayoutAsync();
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

    private static ServiceProvider CreateServices(ModalPresentation? presentation = null) => new ServiceCollection()
        .AddSingleton<OverlayProbe>()
        .AddScoped<PickerDependency>()
        .AddAppShell(shell => shell.DefaultModalPresentation = presentation ?? ModalPresentation.Dialog)
        .BuildServiceProvider(validateScopes: true);
}

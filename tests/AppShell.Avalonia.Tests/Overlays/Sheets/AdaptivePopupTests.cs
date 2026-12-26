namespace AppShell.Avalonia.Tests.Overlays.Sheets;

using global::Avalonia.Controls;
using global::Avalonia.Controls.Templates;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.VisualTree;
using AwesomeAssertions;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Overlays.Dialogs;
using global::AppShell.Avalonia.Overlays.Hosting;
using global::AppShell.Avalonia.Overlays.Modals;
using global::AppShell.Avalonia.Overlays.Popups;
using global::AppShell.Avalonia.Overlays.Results;
using global::AppShell.Avalonia.Tests.Overlays.Sheets.Support;

public sealed class AdaptivePopupTests
{
    [AvaloniaFact]
    public async Task AdaptivePopup_OnResize_MovesTheSameFormAndKeepsItsResult()
    {
        await using var fixture = new BottomSheetFixture();
        var anchor = new PopupAnchorId("warehouse");
        AppShellOverlayHost.SetPopupAnchor(fixture.Opener, anchor);
        fixture.Window.Width = 800;
        await fixture.LayoutAsync();
        var input = new Filters("initial", false);
        OverlayContext<Filters, Filters>? context = null;
        var creations = 0;
        fixture.Host.DataTemplates.Add(new FuncDataTemplate<Filters>(static viewModel => viewModel is not null,
            static (viewModel, _) => new TextBox { Text = viewModel!.Query }));
        var result = fixture.Session.Modals.ShowAsync<Filters, Filters>(input, request =>
        {
            creations++;
            context = request;
            return request.Input;
        }, new ModalPresentation.AnchoredAdaptive(anchor, 650, ModalPlacement.BottomSheet));
        await fixture.LayoutAsync();

        fixture.Host.HasModal.Should().BeTrue();
        fixture.Host.IsContentBlocked.Should().BeFalse();
        var form = FindPopupForm(fixture);
        form.Text = "draft";

        fixture.Window.Width = 480;
        await fixture.LayoutAsync();

        fixture.Host.BottomSheet!.Content.Should().BeSameAs(input);
        fixture.Host.IsContentBlocked.Should().BeTrue();
        fixture.Drawer.GetVisualDescendants().OfType<TextBox>()
            .Should().ContainSingle(control => control.IsEffectivelyVisible).Which.Should().BeSameAs(form);
        form.Text.Should().Be("draft");
        result.IsCompleted.Should().BeFalse();

        fixture.Window.Width = 800;
        await fixture.LayoutAsync();

        fixture.Host.BottomSheet.Should().BeNull();
        FindPopupForm(fixture).Should().BeSameAs(form);
        form.Text.Should().Be("draft");
        creations.Should().Be(1);

        var selected = new Filters("warehouse 42", true);
        context!.Complete(selected);
        (await result.WaitAsync(TimeSpan.FromSeconds(5))).Should().Be(new OverlayResult<Filters>.Completed(selected));
    }

    [AvaloniaFact]
    public async Task AdaptivePopup_WhenAnchorDisappears_CanKeepTheSameFormInASheet()
    {
        await using var fixture = new BottomSheetFixture();
        var anchor = new PopupAnchorId("warehouse");
        AppShellOverlayHost.SetPopupAnchor(fixture.Opener, anchor);
        fixture.Window.Width = 800;
        await fixture.LayoutAsync();
        var form = new TextBox { Text = "draft" };
        var result = fixture.Session.Modals.ShowAsync<int, string>(1, _ => form,
            new ModalPresentation.AnchoredAdaptive(anchor, 650, ModalPlacement.BottomSheet,
                FallbackOnAnchorLoss: true));
        await fixture.LayoutAsync();
        FindPopupForm(fixture).Should().BeSameAs(form);

        fixture.Opener.IsVisible = false;
        await fixture.LayoutAsync();
        fixture.Opener.IsVisible = true;
        await fixture.LayoutAsync();

        fixture.Host.BottomSheet!.Content.Should().BeSameAs(form);
        form.Text.Should().Be("draft");
        result.IsCompleted.Should().BeFalse();
        (await fixture.Session.Navigation.GoBackAsync()).Should().Be(NavigationResult.Completed);
        (await result.WaitAsync(TimeSpan.FromSeconds(5))).Should()
            .Be(new OverlayResult<string>.Closed(OverlayDismissal.Dismissed));
    }

    [AvaloniaFact]
    public async Task AdaptivePopup_WhenAnchorDisappearsWithoutFallback_ClosesWithAnchorUnavailable()
    {
        await using var fixture = new BottomSheetFixture();
        var anchor = new PopupAnchorId("warehouse");
        AppShellOverlayHost.SetPopupAnchor(fixture.Opener, anchor);
        fixture.Window.Width = 800;
        await fixture.LayoutAsync();
        var result = fixture.Session.Modals.ShowAsync<int, string>(1, static _ => "picker",
            new ModalPresentation.AnchoredAdaptive(anchor, 650, ModalPlacement.BottomSheet));
        await fixture.LayoutAsync();

        fixture.Opener.IsVisible = false;

        (await result.WaitAsync(TimeSpan.FromSeconds(5))).Should()
            .Be(new OverlayResult<string>.Closed(OverlayDismissal.AnchorUnavailable));
        fixture.Host.HasModal.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task AdaptivePopup_CanAskForConfirmationWithoutReplacingTheFormOrSkippingTheQueue()
    {
        await using var fixture = new BottomSheetFixture();
        var anchor = new PopupAnchorId("warehouse");
        AppShellOverlayHost.SetPopupAnchor(fixture.Opener, anchor);
        fixture.Window.Width = 800;
        await fixture.LayoutAsync();
        var form = new TextBox { Text = "draft" };
        OverlayContext<int, string>? context = null;
        var shown = fixture.Session.Modals.ShowAsync<int, string>(1, request =>
        {
            context = request;
            request.Dismissal!.CanDismissAsync = async pending => await pending.ConfirmAsync("Discard draft?");
            return form;
        }, new ModalPresentation.AnchoredAdaptive(anchor, 650, ModalPlacement.BottomSheet));
        var queued = fixture.Session.Dialogs.ShowAsync<int, string>(2, static _ => "queued");
        await fixture.LayoutAsync();

        FindPopupForm(fixture).Should().BeSameAs(form);
        fixture.Host.Dialog.Should().BeNull();
        (await fixture.Session.Navigation.GoBackAsync()).Should().Be(NavigationResult.Completed);
        await fixture.LayoutAsync();
        var confirmation = fixture.Host.Dialog!.Content.Should().BeOfType<ConfirmationPrompt>().Which;
        confirmation.CancelCommand.Execute(null);
        await fixture.LayoutAsync();

        FindPopupForm(fixture).Should().BeSameAs(form);
        form.Text.Should().Be("draft");
        shown.IsCompleted.Should().BeFalse();
        queued.IsCompleted.Should().BeFalse();

        context!.Complete("accepted");
        (await shown.WaitAsync(TimeSpan.FromSeconds(5))).Should().Be(new OverlayResult<string>.Completed("accepted"));
        fixture.Host.Dialog!.Content.Should().Be("queued");
    }

    [AvaloniaFact]
    public async Task AdaptivePopup_CustomTemplateReceivesTheSamePresentationAndKeepsTheForm()
    {
        await using var fixture = new BottomSheetFixture();
        var anchor = new PopupAnchorId("warehouse");
        AppShellOverlayHost.SetPopupAnchor(fixture.Opener, anchor);
        Decorator? templateRoot = null;
        OverlayPresentation? templateData = null;
        fixture.Host.PopupTemplate = new FuncDataTemplate<OverlayPresentation>((presentation, _) =>
        {
            templateData = presentation;
            templateRoot = new Decorator();
            AppShellOverlayHost.SetPresentationContent(templateRoot, presentation);
            return templateRoot;
        });
        fixture.Window.Width = 800;
        await fixture.LayoutAsync();
        var form = new TextBox();
        var shown = fixture.Session.Modals.ShowAsync<int, string>(1, _ => form,
            new ModalPresentation.AnchoredAdaptive(anchor, 650, ModalPlacement.BottomSheet));
        await fixture.LayoutAsync();

        templateRoot!.DataContext.Should().BeSameAs(templateData);
        FindPopupForm(fixture).Should().BeSameAs(form);

        fixture.Window.Width = 480;
        await fixture.LayoutAsync();

        fixture.Host.BottomSheet.Should().BeSameAs(templateData);
        fixture.Host.BottomSheet!.Content.Should().BeSameAs(form);
        shown.IsCompleted.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task AdaptivePopup_WhenOpeningFails_FaultsTheRequestAndAdvancesTheModalQueue()
    {
        const string TemplateFailure = "The popup template could not be built.";
        await using var fixture = new BottomSheetFixture();
        var anchor = new PopupAnchorId("warehouse");
        AppShellOverlayHost.SetPopupAnchor(fixture.Opener, anchor);
        fixture.Host.PopupTemplate =
            new FuncDataTemplate<OverlayPresentation>(static (_, _) =>
                throw new InvalidOperationException(TemplateFailure));
        await fixture.LayoutAsync();
        var shown = fixture.Session.Modals.ShowAsync<int, string>(1, static _ => "picker",
            new ModalPresentation.AnchoredAdaptive(anchor, 650, ModalPlacement.BottomSheet));
        var queued = fixture.Session.Dialogs.ShowAsync<int, string>(2, static _ => "queued");
        await fixture.LayoutAsync();
        fixture.Host.BottomSheet.Should().NotBeNull();

        fixture.Window.Width = 800;
        await fixture.LayoutAsync();

        Func<Task> waitForFault = async () => await shown.WaitAsync(TimeSpan.FromSeconds(5));
        await waitForFault.Should().ThrowAsync<InvalidOperationException>().WithMessage(TemplateFailure);
        fixture.Host.Dialog!.Content.Should().Be("queued");
        queued.IsCompleted.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task AdaptivePopup_WhenDetachingThrows_FaultsTheRequestAndAdvancesTheModalQueue()
    {
        await using var fixture = new BottomSheetFixture();
        var anchor = new PopupAnchorId("warehouse");
        AppShellOverlayHost.SetPopupAnchor(fixture.Opener, anchor);
        fixture.Window.Width = 800;
        await fixture.LayoutAsync();
        var form = new TextBox();
        OverlayContext<int, string>? editor = null;
        var popup = fixture.Session.Modals.ShowAsync<int, string>(1, context =>
        {
            editor = context;
            return form;
        }, new ModalPresentation.AnchoredAdaptive(anchor, 650, ModalPlacement.BottomSheet));
        await fixture.LayoutAsync();
        FindPopupForm(fixture).Should().BeSameAs(form);
        var queued = fixture.Session.Dialogs.ShowAsync<int, bool>(2, _ => "queued");
        await fixture.LayoutAsync();
        fixture.Host.Dialog.Should().BeNull();
        var failure = new InvalidOperationException("Popup detach failed.");
        form.DetachedFromVisualTree += (_, _) => throw failure;

        editor!.Complete("accepted");

        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => popup.WaitAsync(TimeSpan.FromSeconds(5)));
        error.Should().BeSameAs(failure);
        await fixture.LayoutAsync();
        fixture.Host.Dialog.Should().NotBeNull();
        fixture.Host.Dialog!.Content.Should().Be("queued");
        queued.IsCompleted.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task AdaptivePopup_WhenFormCompletesOnAttach_ClosesAndCanReuseTheAnchor()
    {
        await using var fixture = new BottomSheetFixture();
        var anchor = new PopupAnchorId("warehouse");
        AppShellOverlayHost.SetPopupAnchor(fixture.Opener, anchor);
        fixture.Window.Width = 800;
        await fixture.LayoutAsync();
        var mode = new ModalPresentation.AnchoredAdaptive(anchor, 650, ModalPlacement.BottomSheet);
        var shown = fixture.Session.Modals.ShowAsync<int, string>(1, request =>
        {
            var form = new TextBox();
            form.AttachedToVisualTree += (_, _) => request.Complete("accepted");
            return form;
        }, mode);

        await fixture.LayoutAsync();

        (await shown.WaitAsync(TimeSpan.FromSeconds(5))).Should().Be(new OverlayResult<string>.Completed("accepted"));
        fixture.Host.HasModal.Should().BeFalse();
        var second = new TextBox();
        var next = fixture.Session.Modals.ShowAsync<int, string>(2, _ => second, mode);
        await fixture.LayoutAsync();
        FindPopupForm(fixture).Should().BeSameAs(second);
        next.IsCompleted.Should().BeFalse();
    }

    private static TextBox FindPopupForm(BottomSheetFixture fixture) =>
        fixture.Window.GetVisualDescendants().OfType<TextBox>()
            .Should().ContainSingle(control => control.IsEffectivelyVisible &&
                                               control.GetVisualAncestors()
                                                   .Any(ancestor => ancestor is FlyoutPresenter)).Which;
}

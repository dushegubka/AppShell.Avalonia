namespace AppShell.Avalonia.Tests.Navigation.DeepLinks;

using AwesomeAssertions;
using Microsoft.Extensions.DependencyInjection;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Controls;
using global::AppShell.Avalonia.Controls.Sections;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.DeepLinks;
using global::AppShell.Avalonia.Tests.Navigation.DeepLinks.Support;
using global::AppShell.Avalonia.Navigation.Results;
using global::AppShell.Avalonia.Overlays.Modals;
using global::AppShell.Avalonia.Overlays.Results;
using global::AppShell.Avalonia.Tests.Navigation.ViewModels.Support;
using global::AppShell.Avalonia.Tests.Overlays.Registration.Support;

public sealed class GeneratedDeepLinkTests
{
    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ReverseLink_NullThatCannotRoundTrip_RejectsBeforeBuildingUri(bool listElement)
    {
        // Arrange
        await using var provider = new ServiceCollection().AddAppShell().BuildServiceProvider(true);
        await using var window = new ShellWindow(provider);
        var links = window.Navigation.Links;
        var valid = new OrderLink(Guid.NewGuid(), Tag: ["item", ""]);
        var invalid = listElement ? valid with { Tag = ["item", null] } : valid with { View = null };

        // Act
        Action create = () => links.CreateUri(AppShellPages.OrderLink, invalid, "relative");

        // Assert
        create.Should().Throw<ArgumentException>();
        var uri = links.CreateUri(AppShellPages.OrderLink, valid, "relative");
        links.TryResolve(uri, out var match).Should().BeTrue();
        match!.Input.Should().BeEquivalentTo(valid);
    }

    [AvaloniaTheory]
    [InlineData("")]
    [InlineData("details")]
    public async Task ReverseLink_CustomConverterPreservesNullElementsAndExplicitView(string view)
    {
        // Arrange
        await using var provider = new ServiceCollection().AddAppShell().BuildServiceProvider(true);
        await using var window = new ShellWindow(provider);
        var links = window.Navigation.Links;
        var input = new OrderLink(Guid.NewGuid(), View: view, Labels: ["label", null, ""]);

        // Act
        var uri = links.CreateUri(AppShellPages.OrderLink, input, "relative");

        // Assert
        links.TryResolve(uri, out var match).Should().BeTrue();
        match!.Input.Should().BeEquivalentTo(input, options => options.WithStrictOrdering());
    }

    [AvaloniaFact]
    public async Task ParameterlessTarget_UsesSectionHistoryAndItsPageLifetime()
    {
        await using var provider = new ServiceCollection().AddKeyedScoped<GeneratedEditorService>("editor")
            .AddAppShell().BuildServiceProvider(true);
        await using var window = new ShellWindow(provider);
        var drafts = new ShellSection { Id = "drafts", Content = new ContentPage(), PageTransition = null };
        window.Shell.Items.Add(drafts);
        var links = window.Navigation.Links;
        var uri = links.CreateUri<GeneratedEditorViewModel>();
        links.TryResolve(uri, out var match).Should().BeTrue();
        match!.Input.Should().BeNull();
        (await window.Navigation.OpenAsync(uri)).Should().Be(NavigationResult.Completed);
        window.Shell.SelectedSection.Should().BeSameAs(drafts);
        var editor = drafts.CurrentPage!.DataContext.Should().BeOfType<GeneratedEditorViewModel>().Which;
        await window.Session.Navigation.GoBackAsync();
        await window.Session.WhenPagesReleasedAsync();
        editor.IsDisposed.Should().BeTrue();
        await window.Session.Navigation.GoBackAsync();
        window.Shell.SelectedSection.Should().BeSameAs(window.Section);
    }

    [AvaloniaFact]
    public async Task Constructor_DisallowsMixingSessions()
    {
        await using var provider = new ServiceCollection().AddAppShell().BuildServiceProvider(true);
        await using var first = new ShellWindow(provider);
        await using var second = new ShellWindow(provider);
        var navigation = first.Navigation;
        var session = second.Session;
        Action create = () => _ = new ShellDeepLinks(navigation, session);
        create.Should().Throw<ArgumentException>();
    }

    [AvaloniaFact]
    public async Task ReverseLink_KeepsIntermediateDefaultsAndOmitsTrailingDefaults()
    {
        await using var provider = new ServiceCollection().AddAppShell().BuildServiceProvider(true);
        await using var window = new ShellWindow(provider);
        var links = window.Navigation.Links;
        var input = new OrderLink(Guid.NewGuid(), 42, "reviews");
        var uri = links.CreateUri(AppShellPages.OrderLink, input, "catalog");
        uri.OriginalString.Should().EndWith("/42/1/reviews");
        links.TryResolve(uri, out var match).Should().BeTrue();
        match!.Input.Should().Be(input);
        links.CreateUri(AppShellPages.OrderLink, input with { Tab = null }, "catalog").OriginalString
            .Should().EndWith("/42");
    }

    [AvaloniaFact]
    public async Task GeneratedRecord_RoundTripsAndOpensInOnlyOneWindow()
    {
        await using var provider = new ServiceCollection().AddAppShell().BuildServiceProvider(true);
        await using var first = new ShellWindow(provider);
        await using var second = new ShellWindow(provider);
        var links = first.Navigation.Links;
        var input = new OrderLink(Guid.NewGuid(), 43, Tag: ["R&D", "a+b"], Day: DayOfWeek.Friday,
            Date: new DateOnly(2026, 12, 12), Fragment: "section 2");
        var uri = links.CreateUri(AppShellPages.OrderLink, input, "relative");
        uri.IsAbsoluteUri.Should().BeFalse();
        uri.OriginalString.Should().Contain("R%26D").And.NotContain("Page=");
        links.TryResolve(uri, out var match).Should().BeTrue();
        match!.Input.Should().BeEquivalentTo(input);
        first.Section.NavigationStack.Should().ContainSingle();

        (await first.Navigation.OpenAsync(uri)).Should().Be(NavigationResult.Completed);
        first.Section.CurrentPage!.DataContext.Should().BeOfType<OrderLinkViewModel>().Which.Input.Should()
            .BeEquivalentTo(input);
        second.Section.NavigationStack.Should().ContainSingle();
        links.Remove("/stores/{store}/orders/{order_id}/{tab?}").Should().BeTrue();
        second.Navigation.Links.Matches(uri).Should().BeTrue();
    }

    [AvaloniaFact]
    public async Task GeneratedResult_IsAwaitedAndBackPreservesTheCloseReason()
    {
        await using var provider = new ServiceCollection().AddAppShell().BuildServiceProvider(true);
        await using var window = new ShellWindow(provider);
        var uri = new Uri("travel://scanner/QR");
        var pushed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        window.Section.Pushed += (_, _) => pushed.TrySetResult();
        var pending = window.Navigation.Links.OpenForResultAsync<int>(uri);
        await pushed.Task.WaitAsync(TimeSpan.FromSeconds(5));
        var viewModel = window.Section.CurrentPage!.DataContext.Should().BeOfType<TicketScannerViewModel>().Which;
        await viewModel.AcceptAsync(81);
        (await pending.WaitAsync(TimeSpan.FromSeconds(5))).Page.Should().Be(new ShellPageResult<int>.Completed(81));
        var reopened = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        window.Section.Pushed += (_, _) => reopened.TrySetResult();
        var back = window.Navigation.Links.OpenForResultAsync<int>(uri);
        await reopened.Task.WaitAsync(TimeSpan.FromSeconds(5));
        await window.Session.Navigation.GoBackAsync();
        (await back.WaitAsync(TimeSpan.FromSeconds(5))).Page.Should().BeOfType<ShellPageResult<int>.Closed>();
    }

    [AvaloniaFact]
    public async Task GeneratedForm_UsesConfiguredSurfaceAndReleasesItsScope()
    {
        await using var services = new ServiceCollection().AddSingleton<OverlayProbe>().AddScoped<PickerDependency>()
            .AddAppShell().BuildServiceProvider(true);
        await using var fixture = new GeneratedOverlayFixture(services);
        var links = fixture.Links;
        links.Present(AppShellOverlays.NumberPicker, ModalPresentation.BottomSheet);
        var uri = links.CreateUri(AppShellOverlays.NumberPicker, 42);
        var pending = links.OpenForResultAsync<string>(uri);
        await fixture.LayoutAsync();
        var viewModel = await services.GetRequiredService<OverlayProbe>().Opened.Reader.ReadAsync().AsTask()
            .WaitAsync(TimeSpan.FromSeconds(5));
        fixture.Host.BottomSheet.Should().NotBeNull();
        viewModel.Input.Should().Be(42);
        viewModel.Accept();
        (await pending.WaitAsync(TimeSpan.FromSeconds(5))).Form.Should().Be(new OverlayResult<string>.Completed("42"));
        viewModel.Dependency.IsDisposed.Should().BeTrue();
    }
}

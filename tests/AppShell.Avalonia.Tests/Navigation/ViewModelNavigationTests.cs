namespace AppShell.Avalonia.Tests.Navigation;

using AwesomeAssertions;
using Microsoft.Extensions.DependencyInjection;

using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Navigation;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Templates;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Styling;
using global::Avalonia.Themes.Fluent;
using global::Avalonia.VisualTree;

public sealed class ViewModelNavigationTests
{
    [AvaloniaFact]
    public async Task PushViewModelByType_UsesTheMappedPageAndTheOriginatingWindowNavigation()
    {
        await using var services = new ServiceCollection()
            .AddAppShellSession(pages => pages.Map<EditorViewModel, EditorPage>())
            .BuildServiceProvider(validateScopes: true);
        await using var window = new ShellWindow(services);
        await using var otherWindow = new ShellWindow(services);

        var opened = await window.Navigation.PushViewModelAsync<EditorViewModel>();

        opened.Should().Be(NavigationResult.Completed);
        var page = window.Section.CurrentPage.Should().BeOfType<EditorPage>().Which;
        var editor = page.DataContext.Should().BeOfType<EditorViewModel>().Which;
        editor.Navigation.Should().BeSameAs(window.Navigation);
        otherWindow.Section.NavigationStack.Should().ContainSingle();
        editor.IsDisposed.Should().BeFalse();

        (await window.Session.Navigation.GoBackAsync()).Should().Be(NavigationResult.Completed);
        await window.Session.WhenPagesReleasedAsync();

        editor.IsDisposed.Should().BeTrue();
    }

    [AvaloniaFact]
    public async Task PushViewModel_UsesTheRegisteredFactoryWithTheOriginalInstance()
    {
        await using var services = new ServiceCollection()
            .AddAppShellSession(pages => pages.Map<EditorViewModel, EditorPage>(
                fromInstance: static editor => new EditorPage(editor)))
            .BuildServiceProvider(validateScopes: true);
        await using var window = new ShellWindow(services);
        var editor = new EditorViewModel(window.Navigation) { Text = "in progress" };

        var opened = await window.Navigation.PushViewModelAsync(editor);

        opened.Should().Be(NavigationResult.Completed);
        var page = window.Section.CurrentPage.Should().BeOfType<EditorPage>().Which;
        page.DataContext.Should().BeSameAs(editor);

        (await window.Session.Navigation.GoBackAsync()).Should().Be(NavigationResult.Completed);
        await window.Session.WhenPagesReleasedAsync();

        page.IsDisposed.Should().BeTrue();
        editor.Text.Should().Be("in progress");
        editor.IsDisposed.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task PushViewModel_DisposesTheNewPageWhenNavigationIsRejected()
    {
        var existing = new SharedEditor();
        var page = new SharedEditorPage(existing);
        await using var services = new ServiceCollection()
            .AddAppShellSession(pages => pages.Map<SharedEditor, SharedEditorPage>(fromInstance: _ => page))
            .BuildServiceProvider(validateScopes: true);
        await using var window = new ShellWindow(services);
        await window.Session.Navigation.PushAsync(new ShellPageRequest(_ => ValueTask.FromResult(
            new ShellPageContent("guarded", CanLeaveAsync: static _ => ValueTask.FromResult(false)))));

        var opened = await window.Navigation.PushViewModelAsync(existing);
        await window.Session.WhenPagesReleasedAsync();

        opened.Should().Be(NavigationResult.Rejected);
        window.Session.Navigation.Current.CurrentContent.Should().Be("guarded");
        page.IsDisposed.Should().BeTrue();
    }

    [AvaloniaFact]
    public async Task PushViewModel_LeavesAPageOwnedByAnotherWindowAlive()
    {
        EditorPage? reused = null;
        await using var services = new ServiceCollection()
            .AddAppShellSession(pages => pages.Map<EditorViewModel, EditorPage>(fromInstance: _ => reused!))
            .BuildServiceProvider(validateScopes: true);
        await using var first = new ShellWindow(services);
        await using var second = new ShellWindow(services);
        var editor = new EditorViewModel(first.Navigation);
        reused = new EditorPage(editor);
        await first.Session.Navigation.PushAsync(new ShellPageRequest(reused));

        var opened = await second.Navigation.PushViewModelAsync(editor);
        await second.Session.WhenPagesReleasedAsync();

        opened.Should().Be(NavigationResult.Rejected);
        second.Section.NavigationStack.Should().ContainSingle();
        first.Section.CurrentPage.Should().BeSameAs(reused);
        reused.IsDisposed.Should().BeFalse();
        editor.IsDisposed.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task PushViewModel_UsesAvaloniaDataTemplatesWhenTheMapHasNoFactory()
    {
        await using var services = new ServiceCollection()
            .AddAppShellSession(pages => pages.Map<EditorViewModel, EditorPage>())
            .BuildServiceProvider(validateScopes: true);
        await using var window = new ShellWindow(services);
        var editor = new EditorViewModel(window.Navigation) { Text = "draft" };
        window.Shell.DataTemplates.Add(new FuncDataTemplate<EditorViewModel>(
            static (model, _) => new TextBlock { Text = model!.Text }));

        var opened = await window.Navigation.PushViewModelAsync(editor);
        window.Window.UpdateLayout();

        opened.Should().Be(NavigationResult.Completed);
        var page = window.Section.CurrentPage.Should().BeOfType<ContentPage>().Which;
        page.Content.Should().BeSameAs(editor);
        page.GetVisualDescendants().OfType<TextBlock>().Should().Contain(view => view.Text == editor.Text);
    }

    [AvaloniaFact]
    public async Task Map_PreservesAnExplicitModelRegistration()
    {
        var existing = new SharedEditor();
        await using var services = new ServiceCollection()
            .AddSingleton(existing)
            .AddAppShellSession(pages => pages.Map<SharedEditor, SharedEditorPage>())
            .BuildServiceProvider(validateScopes: true);
        await using var window = new ShellWindow(services);

        var opened = await window.Navigation.PushViewModelAsync<SharedEditor>();

        opened.Should().Be(NavigationResult.Completed);
        var page = window.Section.CurrentPage.Should().BeOfType<SharedEditorPage>().Which;
        page.DataContext.Should().BeSameAs(existing);
    }

    [AvaloniaFact]
    public async Task PushViewModelByType_ReturnsUnknownPageForAnUnmappedViewModel()
    {
        await using var services = new ServiceCollection().AddAppShellSession().BuildServiceProvider(validateScopes: true);
        await using var window = new ShellWindow(services);

        var opened = await window.Navigation.PushViewModelAsync<EditorViewModel>();

        opened.Should().Be(NavigationResult.UnknownPage);
        window.Section.NavigationStack.Should().ContainSingle();
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task GeneratedRegistration_OpensBothWaysAndReleasesOnlyOwnedDependencies(bool createEditor)
    {
        await using var services = new ServiceCollection()
            .AddKeyedScoped<GeneratedEditorService>("editor")
            .AddAppShellPages()
            .BuildServiceProvider(validateScopes: true);
        await using var window = new ShellWindow(services);
        var existing = new GeneratedEditor();

        var opened = createEditor
            ? await window.Navigation.PushViewModelAsync<GeneratedEditor>()
            : await window.Navigation.PushViewModelAsync(existing);

        opened.Should().Be(NavigationResult.Completed);
        var page = window.Section.CurrentPage.Should().BeOfType<GeneratedEditorPage>().Which;
        var editor = page.DataContext.Should().BeOfType<GeneratedEditor>().Which;
        if (createEditor)
        {
            editor.Should().NotBeSameAs(existing);
        }
        else
        {
            editor.Should().BeSameAs(existing);
        }

        page.RequestedLimit.Should().BeNull();
        page.Amount.Should().Be(decimal.MaxValue);
        double.IsNaN(page.Timeout).Should().BeTrue();
        page.Service.IsDisposed.Should().BeFalse();
        (await window.Session.Navigation.GoBackAsync()).Should().Be(NavigationResult.Completed);
        await window.Session.WhenPagesReleasedAsync();

        page.IsDisposed.Should().BeTrue();
        page.Service.IsDisposed.Should().BeTrue();
        editor.IsDisposed.Should().Be(createEditor);
        existing.IsDisposed.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task GeneratedRegistration_RejectedExistingModelReleasesThePageScope()
    {
        GeneratedEditorService? dependency = null;
        await using var services = new ServiceCollection()
            .AddKeyedScoped("editor", (_, _) => dependency = new GeneratedEditorService())
            .AddAppShellPages()
            .BuildServiceProvider(validateScopes: true);
        await using var window = new ShellWindow(services);
        await window.Session.Navigation.PushAsync(new ShellPageRequest(_ => ValueTask.FromResult(
            new ShellPageContent("guarded", CanLeaveAsync: static _ => ValueTask.FromResult(false)))));
        var existing = new GeneratedEditor();

        var opened = await window.Navigation.PushViewModelAsync(existing);
        await window.Session.WhenPagesReleasedAsync();

        opened.Should().Be(NavigationResult.Rejected);
        dependency.Should().NotBeNull();
        dependency!.IsDisposed.Should().BeTrue();
        existing.IsDisposed.Should().BeFalse();
        window.Session.Navigation.Current.CurrentContent.Should().Be("guarded");
    }

    [AvaloniaFact]
    public async Task Group_SharesOnlyGroupServicesAndDisposesAfterLastPage()
    {
        // Arrange
        await using var services = new ServiceCollection().AddAppShellPages()
            .AddTransient<SharedDraft>()
            .AddAppShellGroupState<SharedDraft>().BuildServiceProvider(validateScopes: true);
        await using var window = new ShellWindow(services);
        await using var other = new ShellWindow(services);
        var group = new ShellPageGroup();
        var options = new ShellPageOptions { Group = group };

        // Act
        (await window.Navigation.PushViewModelAsync<GroupStep>(options)).Should().Be(NavigationResult.Completed);
        var first = window.Section.CurrentPage!.DataContext.Should().BeOfType<GroupStep>().Which;
        (await window.Navigation.PushViewModelAsync<GroupStep>(options)).Should().Be(NavigationResult.Completed);
        var second = window.Section.CurrentPage!.DataContext.Should().BeOfType<GroupStep>().Which;

        // Assert
        first.Should().NotBeSameAs(second);
        first.Draft.Should().BeSameAs(second.Draft);
        (await other.Navigation.PushViewModelAsync<GroupStep>(options)).Should().Be(NavigationResult.Rejected);
        var independent = new ShellPageOptions { Group = new ShellPageGroup() };
        (await other.Navigation.PushViewModelAsync<GroupStep>(independent)).Should().Be(NavigationResult.Completed);
        var separate = other.Section.CurrentPage!.DataContext.Should().BeOfType<GroupStep>().Which;
        separate.Draft.Should().NotBeSameAs(first.Draft);
        await window.Session.Navigation.GoBackAsync();
        await window.Session.WhenPagesReleasedAsync();
        second.Disposed.Should().BeTrue();
        first.Disposed.Should().BeFalse();
        first.Draft.DisposeCount.Should().Be(0);
        await window.Session.Navigation.GoBackAsync();
        await window.Session.WhenPagesReleasedAsync();
        first.Disposed.Should().BeTrue();
        first.Draft.DisposeCount.Should().Be(1);
        separate.Draft.DisposeCount.Should().Be(0);
        (await window.Navigation.PushViewModelAsync<GroupStep>(options)).Should().Be(NavigationResult.Rejected);
    }

    [AvaloniaFact]
    public async Task Group_UnknownSectionDoesNotReserveAnUnusedGroup()
    {
        // Arrange
        await using var services = new ServiceCollection().AddAppShellPages()
            .AddAppShellGroupState<SharedDraft>().BuildServiceProvider(validateScopes: true);
        await using var first = new ShellWindow(services);
        await using var second = new ShellWindow(services);
        var group = new ShellPageGroup();

        // Act
        var denied = await first.Navigation.PushViewModelAsync<GroupStep>(new ShellPageOptions
        {
            Section = new ShellSectionId("missing"),
            Group = group
        });

        // Assert
        denied.Should().Be(NavigationResult.UnknownSection);
        (await second.Navigation.PushViewModelAsync<GroupStep>(new ShellPageOptions { Group = group }))
            .Should().Be(NavigationResult.Completed);
    }

    [AvaloniaFact]
    public async Task Group_LazySectionCanBeRemovedAndReopenedWithFreshState()
    {
        // Arrange
        await using var services = new ServiceCollection().AddAppShellPages()
            .AddAppShellGroupState<SharedDraft>().BuildServiceProvider(validateScopes: true);
        await using var window = new ShellWindow(services);
        var group = new ShellPageGroup();
        var options = new ShellPageOptions { Group = group };
        var id = new ShellSectionId("lazy");
        var lazy = new ShellSection
        {
            Id = id.Value,
            PageTransition = null,
            RootPageRequest = new ShellPageRequest(static _ => ValueTask.FromResult(new ShellPageContent("root")))
            {
                Options = options
            }
        };
        window.Shell.Items.Add(lazy);
        var navigation = window.Session.Navigation;
        (await navigation.SelectSectionAsync(id)).Should().Be(NavigationResult.Completed);
        (await window.Navigation.PushViewModelAsync<GroupStep>(options)).Should().Be(NavigationResult.Completed);
        var draft = lazy.CurrentPage!.DataContext.Should().BeOfType<GroupStep>().Which.Draft;

        // Act
        await navigation.SelectSectionAsync(new ShellSectionId("main"));
        window.Shell.Items.Remove(lazy);
        await window.Session.WhenPagesReleasedAsync();
        window.Shell.Items.Add(lazy);
        var reopened = await navigation.SelectSectionAsync(id);

        // Assert
        draft.DisposeCount.Should().Be(1);
        reopened.Should().Be(NavigationResult.Completed);
        lazy.NavigationStack.Should().ContainSingle();
        (await window.Navigation.PushViewModelAsync<GroupStep>(options)).Should().Be(NavigationResult.Completed);
        lazy.CurrentPage!.DataContext.Should().BeOfType<GroupStep>().Which.Draft.Should().NotBeSameAs(draft);
    }

    [AvaloniaFact]
    public async Task Group_RefusedFirstOpeningReleasesResourcesAndAllowsRetry()
    {
        // Arrange
        var created = new List<SharedDraft>();
        await using var services = new ServiceCollection().AddAppShellPages()
            .AddAppShellGroupState<SharedDraft>(_ =>
            {
                var state = new SharedDraft();
                created.Add(state);
                return state;
            }).BuildServiceProvider(validateScopes: true);
        await using var window = new ShellWindow(services);
        var options = new ShellPageOptions { Group = new ShellPageGroup() };
        var reject = true;
        window.Section.CurrentPage!.Navigating += args =>
        {
            args.Cancel = reject;
            return Task.CompletedTask;
        };

        // Act
        var denied = await window.Navigation.PushViewModelAsync<GroupStep>(options);
        await window.Session.WhenPagesReleasedAsync();
        reject = false;
        var retry = await window.Navigation.PushViewModelAsync<GroupStep>(options);

        // Assert
        denied.Should().Be(NavigationResult.Rejected);
        retry.Should().Be(NavigationResult.Completed);
        created.Should().HaveCount(2);
        created[0].DisposeCount.Should().Be(1);
        created[1].DisposeCount.Should().Be(0);
    }

    [AvaloniaFact]
    public async Task DeepLinks_WithoutDi_RejectDuplicatesAndRespectCancellation()
    {
        // Arrange
        var opened = 0;
        var routes = new ShellDeepLinks().Map<int>("sample://items/{id}", (id, _) =>
        {
            opened = id;
            return Task.FromResult(NavigationResult.Completed);
        });
        var uri = new Uri("sample://items/27");

        // Act
        Action duplicate = () => routes.Map<int>("sample://items/{other}",
            static (_, _) => Task.FromResult(NavigationResult.Completed));
        var skipped = routes.OpenAsync(uri, new CancellationToken(true));

        // Assert
        duplicate.Should().Throw<ArgumentException>();
        skipped.IsCanceled.Should().BeTrue();
        opened.Should().Be(0);
        (await routes.OpenAsync(uri)).Should().Be(NavigationResult.Completed);
        opened.Should().Be(27);
    }

    [AvaloniaFact]
    public async Task DeepLinks_ValidateTheOriginAndTypedInputBeforeOpeningGeneratedPages()
    {
        // Arrange
        await using var services = new ServiceCollection().AddAppShellPages().BuildServiceProvider(validateScopes: true);
        await using var window = new ShellWindow(services);
        var links = new ShellDeepLinks(window.Navigation)
            .Map("travel://flights/{number}", AppShellPages.FlightStatus)
            .Map("travel://scan/{format}", AppShellPages.TicketScanner);

        // Act
        foreach (var invalid in new[] { "https://flights/42", "travel://other/42", "travel://flights/abc",
                     "travel://flights/42/5", "travel://flights/4%2F2", "travel://me@flights/1", "relative",
                     "travel://scan/QR code", "travel://scan/BAD%ZZ", "travel://scan/QR?key=1" })
        {
            (await links.OpenAsync(new Uri(invalid, UriKind.RelativeOrAbsolute))).Should().Be(NavigationResult.UnknownPage);
        }

        // Assert
        window.Section.NavigationStack.Should().ContainSingle();
        (await links.OpenAsync(new Uri("travel://flights/422"))).Should().Be(NavigationResult.Completed);
        window.Section.CurrentPage!.DataContext.Should().BeOfType<FlightStatusViewModel>()
            .Which.FlightNumber.Should().Be(422);
        (await links.OpenAsync(new Uri("travel://scan/QR%20code"))).Should().Be(NavigationResult.Completed);
        window.Section.CurrentPage!.DataContext.Should().BeOfType<TicketScannerViewModel>()
            .Which.Format.Should().Be("QR code");
    }

    [AvaloniaFact]
    public async Task GeneratedInput_IsInjectedIntoTheViewModelInItsOwnScope()
    {
        await using var services = new ServiceCollection().AddAppShellPages().BuildServiceProvider(validateScopes: true);
        await using var window = new ShellWindow(services);

        var opened = await window.Navigation.PushAsync(AppShellPages.FlightStatus, 422);

        opened.Should().Be(NavigationResult.Completed);
        var page = window.Section.CurrentPage.Should().BeOfType<FlightStatusPage>().Which;
        var model = page.DataContext.Should().BeOfType<FlightStatusViewModel>().Which;
        model.FlightNumber.Should().Be(422);
        model.Navigation.Should().BeSameAs(window.Navigation);
        model.IsDisposed.Should().BeFalse();

        (await window.Session.Navigation.GoBackAsync()).Should().Be(NavigationResult.Completed);
        await window.Session.WhenPagesReleasedAsync();

        model.IsDisposed.Should().BeTrue();
    }

    [AvaloniaFact]
    public async Task GeneratedResults_AreAddressedToEachOpeningAndBackClosesOnlyItsOwnResult()
    {
        await using var services = new ServiceCollection().AddAppShellPages().BuildServiceProvider(validateScopes: true);
        await using var first = new ShellWindow(services);
        await using var second = new ShellWindow(services);
        var firstOpening = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var secondOpening = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        first.Section.Pushed += (_, _) => firstOpening.TrySetResult();
        second.Section.Pushed += (_, _) => secondOpening.TrySetResult();

        var firstResult = first.Navigation.PushForResultAsync(AppShellPages.TicketScanner, "QR");
        var secondResult = second.Navigation.PushForResultAsync(AppShellPages.TicketScanner, "EAN");
        await Task.WhenAll(firstOpening.Task, secondOpening.Task).WaitAsync(TimeSpan.FromSeconds(5));

        var firstModel = first.Section.CurrentPage!.DataContext.Should().BeOfType<TicketScannerViewModel>().Which;
        var secondModel = second.Section.CurrentPage!.DataContext.Should().BeOfType<TicketScannerViewModel>().Which;
        firstModel.Format.Should().Be("QR");
        secondModel.Format.Should().Be("EAN");
        (await firstModel.AcceptAsync(123)).Should().Be(NavigationResult.Completed);
        (await firstResult).Should().Be(new ShellPageResult<int>.Completed(123));
        secondResult.IsCompleted.Should().BeFalse();

        (await second.Session.Navigation.GoBackAsync()).Should().Be(NavigationResult.Completed);
        (await secondResult).Should().Be(new ShellPageResult<int>.Closed(ShellPageDismissal.Dismissed));
    }

    [AvaloniaFact]
    public async Task GeneratedResultTarget_CanAlsoOpenWithoutWaitingForTheResult()
    {
        await using var services = new ServiceCollection().AddAppShellPages().BuildServiceProvider(validateScopes: true);
        await using var window = new ShellWindow(services);

        var opened = await window.Navigation.PushAsync(AppShellPages.TicketScanner, "QR");

        opened.Should().Be(NavigationResult.Completed);
        var model = window.Section.CurrentPage!.DataContext.Should().BeOfType<TicketScannerViewModel>().Which;
        model.Format.Should().Be("QR");
        (await model.AcceptAsync(42)).Should().Be(NavigationResult.Completed);
        window.Section.NavigationStack.Should().ContainSingle();

        var reopened = await window.Navigation.PushViewModelAsync(model);
        reopened.Should().Be(NavigationResult.InputRequired);
        window.Section.NavigationStack.Should().ContainSingle();
    }

    [AvaloniaFact]
    public async Task GeneratedInput_ReportsMissingInputForAnUnqualifiedViewModelPush()
    {
        await using var services = new ServiceCollection().AddAppShellPages().BuildServiceProvider(validateScopes: true);
        await using var window = new ShellWindow(services);

        var opened = await window.Navigation.PushViewModelAsync<FlightStatusViewModel>();

        opened.Should().Be(NavigationResult.InputRequired);
        window.Section.NavigationStack.Should().ContainSingle();
    }

    [AvaloniaFact]
    public async Task GeneratedResult_ReturnsNotOpenedWhenOpeningIsRejected()
    {
        await using var services = new ServiceCollection().AddAppShellPages().BuildServiceProvider(validateScopes: true);
        await using var window = new ShellWindow(services);
        await window.Session.Navigation.PushAsync(new ShellPageRequest(_ => ValueTask.FromResult(
            new ShellPageContent("guarded", CanLeaveAsync: static _ => ValueTask.FromResult(false)))));

        var result = await window.Navigation.PushForResultAsync(AppShellPages.TicketScanner, "QR");

        result.Should().Be(new ShellPageResult<int>.NotOpened(NavigationResult.Rejected));
        window.Session.Navigation.Current.CurrentContent.Should().Be("guarded");
    }

    private sealed class ShellWindow : IAsyncDisposable
    {
        private readonly AsyncServiceScope _scope;

        public ShellWindow(IServiceProvider services)
        {
            _scope = services.CreateAsyncScope();
            Session = _scope.ServiceProvider.GetRequiredService<AppShellSession>();
            Navigation = _scope.ServiceProvider.GetRequiredService<IAppShellViewModelNavigation>();
            Section = new ShellSection
            {
                Id = "main",
                Content = new ContentPage { Content = "root" },
                PageTransition = null
            };
            Shell = new AppShell { Session = Session };
            Shell.Items.Add(Section);
            Window = new Window { Width = 480, Height = 400, Content = Shell };
            Window.Styles.Add(new FluentTheme());
            Shell.Theme = Window.FindResource(typeof(TabControl)).Should().BeOfType<ControlTheme>().Which;
            Window.Show();
        }

        public AppShellSession Session { get; }
        public IAppShellViewModelNavigation Navigation { get; }
        public ShellSection Section { get; }
        public AppShell Shell { get; }
        public Window Window { get; }

        public async ValueTask DisposeAsync()
        {
            Window.Close();
            await _scope.DisposeAsync();
        }
    }

    private sealed class EditorViewModel : IAsyncDisposable
    {
        public EditorViewModel(IAppShellViewModelNavigation navigation)
        {
            Navigation = navigation;
        }

        public IAppShellViewModelNavigation Navigation { get; }
        public string? Text { get; init; }
        public bool IsDisposed { get; private set; }

        public ValueTask DisposeAsync()
        {
            IsDisposed = true;
            return ValueTask.CompletedTask;
        }
    }

    private sealed class EditorPage : ContentPage, IAsyncDisposable
    {
        public EditorPage(EditorViewModel editor)
        {
            DataContext = editor;
        }

        public bool IsDisposed { get; private set; }

        public ValueTask DisposeAsync()
        {
            IsDisposed = true;
            return ValueTask.CompletedTask;
        }
    }

    private sealed class SharedEditor
    {
    }

    private sealed class SharedEditorPage : ContentPage, IDisposable
    {
        public SharedEditorPage(SharedEditor editor)
        {
            DataContext = editor;
        }

        public bool IsDisposed { get; private set; }

        public void Dispose() => IsDisposed = true;
    }
}

internal sealed class SharedDraft : IDisposable
{
    public int DisposeCount { get; private set; }

    public void Dispose() => DisposeCount++;
}

internal sealed class GroupStep : IDisposable
{
    public GroupStep(ShellGroupState<SharedDraft> draft)
    {
        Draft = draft.Value;
    }

    public SharedDraft Draft { get; }
    public bool Disposed { get; private set; }
    public void Dispose() => Disposed = true;
}

[AppShellPage<GroupStep>]
internal sealed class GroupStepPage : ContentPage
{
    public GroupStepPage(GroupStep step)
    {
        DataContext = step;
    }
}

internal sealed class GeneratedEditor : IDisposable
{
    public bool IsDisposed { get; private set; }

    public void Dispose() => IsDisposed = true;
}

internal sealed class GeneratedEditorService : IDisposable
{
    public bool IsDisposed { get; private set; }

    public void Dispose() => IsDisposed = true;
}

[AppShellPage<GeneratedEditor>]
internal sealed class GeneratedEditorPage : ContentPage, IDisposable
{
    public GeneratedEditorPage(GeneratedEditor editor)
    {
        throw new InvalidOperationException();
    }

    [ActivatorUtilitiesConstructor]
    public GeneratedEditorPage(GeneratedEditor editor, [FromKeyedServices("editor")] GeneratedEditorService service,
        int? requestedLimit = null, decimal amount = decimal.MaxValue, double timeout = double.NaN)
    {
        DataContext = editor;
        Service = service;
        RequestedLimit = requestedLimit;
        Amount = amount;
        Timeout = timeout;
    }

    public GeneratedEditorService Service { get; }
    public int? RequestedLimit { get; }
    public decimal Amount { get; }
    public double Timeout { get; }
    public bool IsDisposed { get; private set; }

    public void Dispose()
    {
        Service.IsDisposed.Should().BeFalse();
        IsDisposed = true;
    }
}

internal sealed class FlightStatusViewModel : IDisposable
{
    private readonly ShellPageInput<int> _input;

    public FlightStatusViewModel(ShellPageInput<int> input, IAppShellViewModelNavigation navigation)
    {
        _input = input;
        Navigation = navigation;
    }

    public int FlightNumber => _input.Value;
    public IAppShellViewModelNavigation Navigation { get; }
    public bool IsDisposed { get; private set; }

    public void Dispose() => IsDisposed = true;
}

[AppShellPage<FlightStatusViewModel>]
internal sealed class FlightStatusPage : ContentPage
{
    public FlightStatusPage(FlightStatusViewModel model)
    {
        DataContext = model;
    }
}

internal sealed class TicketScannerViewModel
{
    private readonly ShellPageContext<string, int> _context;

    public TicketScannerViewModel(ShellPageContext<string, int> context)
    {
        _context = context;
    }

    public string Format => _context.Input;

    public Task<NavigationResult> AcceptAsync(int ticket) => _context.CompleteAsync(ticket);
}

[AppShellPage<TicketScannerViewModel>]
internal sealed class TicketScannerPage : ContentPage
{
    public TicketScannerPage(TicketScannerViewModel model)
    {
        DataContext = model;
    }
}

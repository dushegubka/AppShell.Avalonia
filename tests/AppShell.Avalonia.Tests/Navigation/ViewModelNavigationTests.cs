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

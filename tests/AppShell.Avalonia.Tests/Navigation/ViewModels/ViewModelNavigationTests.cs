namespace AppShell.Avalonia.Tests.Navigation.ViewModels;

using global::Avalonia.Controls;
using global::Avalonia.Controls.Templates;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Styling;
using global::Avalonia.VisualTree;
using AwesomeAssertions;
using Microsoft.Extensions.DependencyInjection;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Registration;
using global::AppShell.Avalonia.Tests.Navigation.ViewModels.Support;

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
        var existing = new SharedEditorViewModel();
        var page = new SharedEditorPage(existing);
        await using var services = new ServiceCollection()
            .AddAppShellSession(pages => pages.Map<SharedEditorViewModel, SharedEditorPage>(fromInstance: _ => page))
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
    public async Task PushViewModel_ForeignPage_DoesNotChangeTitle()
    {
        // Arrange
        var timeout = TimeSpan.FromSeconds(5);
        var editor = new SharedEditorViewModel();
        var page = new SharedEditorPage(editor) { Header = "Original" };
        await using var services = new ServiceCollection()
            .AddAppShellSession(pages => pages.Map<SharedEditorViewModel, SharedEditorPage>(fromInstance: _ => page))
            .BuildServiceProvider(validateScopes: true);
        await using var first = new ShellWindow(services);
        await using var second = new ShellWindow(services);
        await first.Navigation.PushAsync(new ShellPageRequest(page)).WaitAsync(timeout);

        // Act
        var opened = await second.Navigation.PushViewModelAsync(editor, title: "Replacement").WaitAsync(timeout);

        // Assert
        opened.Should().Be(NavigationResult.Rejected);
        page.Header.Should().Be("Original");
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
        window.Shell.DataTemplates.Add(
            new FuncDataTemplate<EditorViewModel>(static (viewModel, _) => new TextBlock { Text = viewModel!.Text }));

        var opened = await window.Navigation.PushViewModelAsync(editor);
        window.Window.UpdateLayout();

        opened.Should().Be(NavigationResult.Completed);
        var page = window.Section.CurrentPage.Should().BeOfType<ContentPage>().Which;
        page.Content.Should().BeSameAs(editor);
        page.GetVisualDescendants().OfType<TextBlock>().Should().Contain(view => view.Text == editor.Text);
    }

    [AvaloniaFact]
    public async Task Map_PreservesAnExplicitViewModelRegistration()
    {
        var existing = new SharedEditorViewModel();
        await using var services = new ServiceCollection()
            .AddSingleton(existing)
            .AddAppShellSession(pages => pages.Map<SharedEditorViewModel, SharedEditorPage>())
            .BuildServiceProvider(validateScopes: true);
        await using var window = new ShellWindow(services);

        var opened = await window.Navigation.PushViewModelAsync<SharedEditorViewModel>();

        opened.Should().Be(NavigationResult.Completed);
        var page = window.Section.CurrentPage.Should().BeOfType<SharedEditorPage>().Which;
        page.DataContext.Should().BeSameAs(existing);
    }

    [AvaloniaFact]
    public async Task PushViewModelByType_ReturnsUnknownPageForAnUnmappedViewModel()
    {
        await using var services =
            new ServiceCollection().AddAppShellSession().BuildServiceProvider(validateScopes: true);
        await using var window = new ShellWindow(services);

        var opened = await window.Navigation.PushViewModelAsync<EditorViewModel>();

        opened.Should().Be(NavigationResult.UnknownPage);
        window.Section.NavigationStack.Should().ContainSingle();
    }
}

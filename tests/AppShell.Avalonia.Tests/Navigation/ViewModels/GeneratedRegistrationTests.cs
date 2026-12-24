namespace AppShell.Avalonia.Tests.Navigation.ViewModels;

using global::Avalonia.Headless.XUnit;
using AwesomeAssertions;
using Microsoft.Extensions.DependencyInjection;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Tests.Navigation.ViewModels.Support;

public sealed class GeneratedRegistrationTests
{
    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task GeneratedRegistration_OpensBothWaysAndReleasesOnlyOwnedDependencies(bool createEditor)
    {
        await using var services = new ServiceCollection()
            .AddKeyedScoped<GeneratedEditorService>("editor")
            .AddAppShell()
            .BuildServiceProvider(validateScopes: true);
        await using var window = new ShellWindow(services);
        var existing = new GeneratedEditorViewModel();

        var opened = createEditor
            ? await window.Navigation.PushViewModelAsync<GeneratedEditorViewModel>()
            : await window.Navigation.PushViewModelAsync(existing);

        opened.Should().Be(NavigationResult.Completed);
        var page = window.Section.CurrentPage.Should().BeOfType<GeneratedEditorPage>().Which;
        var editor = page.DataContext.Should().BeOfType<GeneratedEditorViewModel>().Which;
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
    public async Task GeneratedRegistration_RejectedExistingViewModelReleasesThePageScope()
    {
        GeneratedEditorService? dependency = null;
        await using var services = new ServiceCollection()
            .AddKeyedScoped("editor", (_, _) => dependency = new GeneratedEditorService())
            .AddAppShell()
            .BuildServiceProvider(validateScopes: true);
        await using var window = new ShellWindow(services);
        await window.Session.Navigation.PushAsync(new ShellPageRequest(_ => ValueTask.FromResult(
            new ShellPageContent("guarded", CanLeaveAsync: static _ => ValueTask.FromResult(false)))));
        var existing = new GeneratedEditorViewModel();

        var opened = await window.Navigation.PushViewModelAsync(existing);
        await window.Session.WhenPagesReleasedAsync();

        opened.Should().Be(NavigationResult.Rejected);
        dependency.Should().NotBeNull();
        dependency!.IsDisposed.Should().BeTrue();
        existing.IsDisposed.Should().BeFalse();
        window.Session.Navigation.Current.CurrentContent.Should().Be("guarded");
    }
}

namespace AppShell.Avalonia.Tests.Navigation.ViewModels;

using global::Avalonia.Headless.XUnit;
using AwesomeAssertions;
using Microsoft.Extensions.DependencyInjection;
using global::AppShell.Avalonia.Controls.Sections;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Groups;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Registration;
using global::AppShell.Avalonia.Navigation.Sections;
using global::AppShell.Avalonia.Tests.Navigation.ViewModels.Support;

public sealed class PageGroupTests
{
    [AvaloniaFact]
    public async Task Group_SharesOnlyGroupServicesAndDisposesAfterLastPage()
    {
        // Arrange
        await using var services = new ServiceCollection().AddAppShell()
            .AddTransient<SharedDraft>()
            .AddAppShellGroupState<SharedDraft>().BuildServiceProvider(validateScopes: true);
        await using var window = new ShellWindow(services);
        await using var other = new ShellWindow(services);
        var group = new ShellPageGroup();
        var options = new PageOptions { Group = group };

        // Act
        (await window.Navigation.PushViewModelAsync<GroupStepViewModel>(options)).Should().Be(NavigationResult.Completed);
        var first = window.Section.CurrentPage!.DataContext.Should().BeOfType<GroupStepViewModel>().Which;
        (await window.Navigation.PushViewModelAsync<GroupStepViewModel>(options)).Should().Be(NavigationResult.Completed);
        var second = window.Section.CurrentPage!.DataContext.Should().BeOfType<GroupStepViewModel>().Which;

        // Assert
        first.Should().NotBeSameAs(second);
        first.Draft.Should().BeSameAs(second.Draft);
        (await other.Navigation.PushViewModelAsync<GroupStepViewModel>(options)).Should().Be(NavigationResult.Rejected);
        var independent = new PageOptions { Group = new ShellPageGroup() };
        (await other.Navigation.PushViewModelAsync<GroupStepViewModel>(independent)).Should().Be(NavigationResult.Completed);
        var separate = other.Section.CurrentPage!.DataContext.Should().BeOfType<GroupStepViewModel>().Which;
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
        (await window.Navigation.PushViewModelAsync<GroupStepViewModel>(options)).Should().Be(NavigationResult.Rejected);
    }

    [AvaloniaFact]
    public async Task Group_UnknownSectionDoesNotReserveAnUnusedGroup()
    {
        // Arrange
        await using var services = new ServiceCollection().AddAppShell()
            .AddAppShellGroupState<SharedDraft>().BuildServiceProvider(validateScopes: true);
        await using var first = new ShellWindow(services);
        await using var second = new ShellWindow(services);
        var group = new ShellPageGroup();

        // Act
        var denied = await first.Navigation.PushViewModelAsync<GroupStepViewModel>(new PageOptions
        {
            Section = new ShellSectionId("missing"),
            Group = group
        });

        // Assert
        denied.Should().Be(NavigationResult.UnknownSection);
        (await second.Navigation.PushViewModelAsync<GroupStepViewModel>(new PageOptions { Group = group }))
            .Should().Be(NavigationResult.Completed);
    }

    [AvaloniaFact]
    public async Task Group_LazySectionCanBeRemovedAndReopenedWithFreshState()
    {
        // Arrange
        await using var services = new ServiceCollection().AddAppShell()
            .AddAppShellGroupState<SharedDraft>().BuildServiceProvider(validateScopes: true);
        await using var window = new ShellWindow(services);
        var group = new ShellPageGroup();
        var options = new PageOptions { Group = group };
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
        (await window.Navigation.PushViewModelAsync<GroupStepViewModel>(options)).Should().Be(NavigationResult.Completed);
        var draft = lazy.CurrentPage!.DataContext.Should().BeOfType<GroupStepViewModel>().Which.Draft;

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
        (await window.Navigation.PushViewModelAsync<GroupStepViewModel>(options)).Should().Be(NavigationResult.Completed);
        lazy.CurrentPage!.DataContext.Should().BeOfType<GroupStepViewModel>().Which.Draft.Should().NotBeSameAs(draft);
    }

    [AvaloniaFact]
    public async Task Group_RefusedFirstOpeningReleasesResourcesAndAllowsRetry()
    {
        // Arrange
        var created = new List<SharedDraft>();
        await using var services = new ServiceCollection().AddAppShell()
            .AddAppShellGroupState<SharedDraft>(_ =>
            {
                var state = new SharedDraft();
                created.Add(state);
                return state;
            }).BuildServiceProvider(validateScopes: true);
        await using var window = new ShellWindow(services);
        var options = new PageOptions { Group = new ShellPageGroup() };
        var reject = true;
        window.Section.CurrentPage!.Navigating += args =>
        {
            args.Cancel = reject;
            return Task.CompletedTask;
        };

        // Act
        var denied = await window.Navigation.PushViewModelAsync<GroupStepViewModel>(options);
        await window.Session.WhenPagesReleasedAsync();
        reject = false;
        var retry = await window.Navigation.PushViewModelAsync<GroupStepViewModel>(options);

        // Assert
        denied.Should().Be(NavigationResult.Rejected);
        retry.Should().Be(NavigationResult.Completed);
        created.Should().HaveCount(2);
        created[0].DisposeCount.Should().Be(1);
        created[1].DisposeCount.Should().Be(0);
    }
}

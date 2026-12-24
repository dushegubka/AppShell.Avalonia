namespace AppShell.Avalonia.Tests.Navigation.Lifetimes;

using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using AwesomeAssertions;
using Microsoft.Extensions.DependencyInjection;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Lifecycle;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Events;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Regions;
using global::AppShell.Avalonia.Tests.Lifetimes;
using global::AppShell.Avalonia.Tests.Navigation.ViewModels.Support;

public sealed class PageCollectionTests
{
    private static readonly TimeSpan _timeout = TimeSpan.FromSeconds(8);

    [AvaloniaFact]
    public async Task Back_RegisteredPage_ReleasesViewModelScopeAndSubscriptions()
    {
        // Arrange
        var probe = new CollectionProbe();
        await using var services = new ServiceCollection()
            .AddKeyedScoped("editor", (provider, _) =>
            {
                probe.Watch(provider);
                return new GeneratedEditorService();
            })
            .AddAppShell()
            .BuildServiceProvider(validateScopes: true);
        await using var window = new ShellWindow(services);
        using var listener = window.Session.NavigationEvents.Subscribe<ShellNavigationEvent>(static _ => { });

        // Act
        for (var cycle = 0; cycle < 20; cycle++)
        {
            await OpenAndPopAsync(window, probe).WaitAsync(_timeout);
            await RemoveRegionAsync(window, probe).WaitAsync(_timeout);
            window.Section.StackDepth.Should().Be(1);
        }

        // Assert
        await probe.VerifyReleasedAsync();
        window.Section.StackDepth.Should().Be(1);
    }

    private static async Task OpenAndPopAsync(ShellWindow window, CollectionProbe probe)
    {
        var navigation = window.Navigation;
        (await navigation.PushViewModelAsync<GeneratedEditorViewModel>()).Should().Be(NavigationResult.Completed);
        var page = window.Section.CurrentPage.Should().BeOfType<GeneratedEditorPage>().Which;
        var viewModel = page.DataContext.Should().BeOfType<GeneratedEditorViewModel>().Which;
        var life = new ShellLifecycle();
        var subscriber = new object();
        life.Subscribe<PagePopped>(navigation.NavigationEvents, _ => GC.KeepAlive(subscriber));
        AppShell.SetLifecycle(page, life);
        window.Window.UpdateLayout();
        probe.Watch(page);
        probe.Watch(viewModel);
        probe.Watch(page.Service);
        probe.Watch(life);
        probe.Watch(subscriber);
        probe.Watch((await navigation.GetCurrentPageScopeAsync())!);

        (await navigation.GoBackAsync()).Should().Be(NavigationResult.Completed);
        await window.Session.WhenPagesReleasedAsync();
        window.Window.UpdateLayout();
        page.IsDisposed.Should().BeTrue();
        page.Service.IsDisposed.Should().BeTrue();
        viewModel.IsDisposed.Should().BeTrue();
        life.IsRemoved.Should().BeTrue();
    }

    [AvaloniaFact]
    public async Task Back_RemovedParent_ReleasesNestedRegionAndItsPage()
    {
        // Arrange
        await using var services = new ServiceCollection().AddAppShell().BuildServiceProvider(true);
        await using var window = new ShellWindow(services);
        using var listener = window.Session.NavigationEvents.Subscribe<RegionNavigationEvent>(static _ => { });
        var probe = new CollectionProbe();

        // Act
        await RemoveRegionAsync(window, probe).WaitAsync(_timeout);

        // Assert
        await probe.VerifyReleasedAsync();
        window.Section.StackDepth.Should().Be(1);
    }

    private static async Task RemoveRegionAsync(ShellWindow window, CollectionProbe probe)
    {
        var region = new NavigationRegion();
        var host = new NavigationPage { PageTransition = null };
        AppShell.SetRegion(host, region);
        var parent = new ContentPage { Content = new Grid { Children = { host } } };
        (await window.Navigation.PushAsync(new ShellPageRequest(parent))).Should().Be(NavigationResult.Completed);
        window.Window.UpdateLayout();
        var child = new object();
        (await region.PushViewModelAsync(child)).Should().Be(NavigationResult.Completed);
        probe.Watch(parent);
        probe.Watch(region);
        probe.Watch(host);
        probe.Watch(host.CurrentPage!);
        probe.Watch(child);

        (await window.Navigation.GoBackAsync()).Should().Be(NavigationResult.Completed);
        await window.Session.WhenPagesReleasedAsync();
        window.Window.UpdateLayout();
        region.Parent.Should().BeNull();
    }
}

namespace AppShell.Avalonia.Tests.Navigation.SessionDisposal;

using global::Avalonia.Headless.XUnit;
using AwesomeAssertions;
using Microsoft.Extensions.DependencyInjection;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Session;
using global::AppShell.Avalonia.Tests.Lifetimes;
using global::AppShell.Avalonia.Tests.Navigation.Pages.Support;
using global::AppShell.Avalonia.Tests.Navigation.ViewModels.Support;

public sealed class OwnerRetentionTests
{
    [AvaloniaFact]
    public async Task Dispose_ExplicitProviders_DetachesReferencesWithoutDisposingBorrowedServices()
    {
        // Arrange
        var probe = new CollectionProbe();
        await using var services = new ServiceCollection()
            .AddScoped<GeneratedEditorService>()
            .BuildServiceProvider(true);

        // Act
        var navigator = await EndExplicitSessionAsync(services, probe).WaitAsync(PageScopeNavigationFixture.Timeout);

        // Assert
        await probe.VerifyReleasedAsync();
        navigator.Links.Should().NotBeNull();
        (await navigator.PushViewModelAsync<GeneratedEditorViewModel>().WaitAsync(PageScopeNavigationFixture.Timeout))
            .Should().Be(NavigationResult.HostUnavailable);
    }

    private static async Task<INavigator> EndExplicitSessionAsync(IServiceProvider provider, CollectionProbe probe)
    {
        await using var scope = provider.CreateAsyncScope();
        var service = scope.ServiceProvider.GetRequiredService<GeneratedEditorService>();
        var factory = new ScopeFactory();
        probe.Watch(scope.ServiceProvider);
        probe.Watch(service);
        probe.Watch(factory);
        var session = new AppShellSession { PageServices = scope.ServiceProvider, PageScopeFactory = factory };
        await session.DisposeAsync();
        service.IsDisposed.Should().BeFalse();
        return session.Navigation;
    }

    [AvaloniaFact]
    public async Task Dispose_RetainedNavigator_ReleasesWindowScopeAndItsServices()
    {
        // Arrange
        var probe = new CollectionProbe();
        await using var services = new ServiceCollection()
            .AddAppShell()
            .AddScoped<GeneratedEditorService>()
            .BuildServiceProvider(true);

        // Act
        var navigator = await EndScopeAsync(services, probe).WaitAsync(PageScopeNavigationFixture.Timeout);

        // Assert
        await probe.VerifyReleasedAsync();
        (await navigator.PushAsync(new ShellPageRequest("late")).WaitAsync(PageScopeNavigationFixture.Timeout))
            .Should().Be(NavigationResult.HostUnavailable);
    }

    private static async Task<INavigator> EndScopeAsync(IServiceProvider provider, CollectionProbe probe)
    {
        await using var scope = provider.CreateAsyncScope();
        probe.Watch(scope.ServiceProvider);
        probe.Watch(scope.ServiceProvider.GetRequiredService<GeneratedEditorService>());
        return scope.ServiceProvider.GetRequiredService<INavigator>();
    }

    [AvaloniaFact]
    public async Task Dispose_RetainedSession_ReleasesChangeAndCleanupSubscribers()
    {
        // Arrange
        var probe = new CollectionProbe();
        var session = new AppShellSession();
        AddListeners(session, probe);

        // Act
        await session.DisposeAsync().AsTask().WaitAsync(PageScopeNavigationFixture.Timeout);

        // Assert
        await probe.VerifyReleasedAsync();
        GC.KeepAlive(session);
    }

    private static void AddListeners(AppShellSession session, CollectionProbe probe)
    {
        var changed = new object();
        var cleanup = new object();
        probe.Watch(changed);
        probe.Watch(cleanup);
        session.Navigation.Changed += (_, _) => GC.KeepAlive(changed);
        session.PageCleanupFailed += (_, _) => GC.KeepAlive(cleanup);
    }
}

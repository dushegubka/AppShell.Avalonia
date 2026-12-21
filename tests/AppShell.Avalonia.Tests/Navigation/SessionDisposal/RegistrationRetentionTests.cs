namespace AppShell.Avalonia.Tests.Navigation.SessionDisposal;

using System.Runtime.CompilerServices;
using AwesomeAssertions;
using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.DeepLinks;
using global::AppShell.Avalonia.Navigation.Registration;
using global::AppShell.Avalonia.Navigation.Session;
using global::AppShell.Avalonia.Tests.Lifetimes;
using global::AppShell.Avalonia.Tests.Navigation.Pages.Support;
using Regions;
using global::AppShell.Avalonia.Tests.Navigation.ViewModels.Support;
using Microsoft.Extensions.DependencyInjection;

public sealed class RegistrationRetentionTests
{
    [AvaloniaFact]
    public async Task Links_FailedConfiguration_RetriesWithoutPublishingPartialRoutes()
    {
        // Arrange
        var calls = 0;
        ShellDeepLinks? failed = null;
        await using var container = new ServiceCollection().AddAppShell(options => options.AddLinks(links =>
        {
            if (++calls == 1)
            {
                failed = links;
                links.MapRoute("/incomplete", static (_, _) => Task.FromResult(NavigationResult.Completed));
                throw new FormatException();
            }

            links.MapRoute("/ready", static (_, _) => Task.FromResult(NavigationResult.Completed));
        })).BuildServiceProvider(validateScopes: true);
        await using var scope = container.CreateAsyncScope();
        var session = scope.ServiceProvider.GetRequiredService<AppShellSession>();

        // Act
        Action first = () => _ = session.Navigation.Links;
        first.Should().Throw<FormatException>();
        var router = session.Navigation.Links;

        // Assert
        router.Should().NotBeSameAs(failed);
        router.Matches(new Uri("/incomplete", UriKind.Relative)).Should().BeFalse();
        router.Matches(new Uri("/ready", UriKind.Relative)).Should().BeTrue();
        session.Navigation.Links.Should().BeSameAs(router);
        calls.Should().Be(2);
    }

    [AvaloniaFact]
    public async Task Dispose_RetainedSessionAndLinks_ReleaseRegisteredCallbacks()
    {
        var session = new AppShellSession();
        var links = session.Navigation.Links;
        var probe = new CollectionProbe();
        RegisterFactory(session, probe);
        RegisterInterceptor(links, probe);
        RegisterRoute(links, probe);
        probe.Watch(new object());

        await session.DisposeAsync().AsTask().WaitAsync(PageScopeNavigationFixture.Timeout);

        await probe.VerifyReleasedAsync();
        GC.KeepAlive(session);
        GC.KeepAlive(links);
    }

    [AvaloniaFact]
    public async Task Dispose_ClosedSessionAndLinks_RejectRegistration()
    {
        var session = new AppShellSession();
        var links = session.Navigation.Links;
        await session.DisposeAsync();

        Action restore = () => session.RegisterForRestore(
            ShellPageTarget.ForRegistration<object>().WithRestoration("late"));
        Action map = () => links.MapRoute("/late", static (_, _) =>
            Task.FromResult(NavigationResult.Completed));
        Action intercept = () => links.Intercept = static (_, _) => ValueTask.FromResult(DeepLinkDecision.Allow);

        restore.Should().Throw<ObjectDisposedException>();
        map.Should().Throw<ObjectDisposedException>();
        intercept.Should().Throw<ObjectDisposedException>();
        session.Navigation.Links.Should().BeSameAs(links);
    }

    [AvaloniaFact]
    public async Task Dispose_InsideLinkConfiguration_ClosesTheRouterBeingConfigured()
    {
        AppShellSession? session = null;
        Task? closing = null;
        await using var container = new ServiceCollection().AddAppShell(options => options.AddLinks(links =>
        {
            closing = session!.DisposeAsync().AsTask();
            Action register = () => links.MapRoute("/late", static (_, _) =>
                Task.FromResult(NavigationResult.Completed));
            register.Should().Throw<ObjectDisposedException>();
        })).BuildServiceProvider(validateScopes: true);
        await using var scope = container.CreateAsyncScope();
        session = scope.ServiceProvider.GetRequiredService<AppShellSession>();

        var router = session.Navigation.Links;

        closing.Should().NotBeNull();
        await closing!.WaitAsync(PageScopeNavigationFixture.Timeout);
        session.Navigation.Links.Should().BeSameAs(router);
    }

    [AvaloniaFact]
    public async Task Dispose_BorrowedSession_PreservesOwnerRegistrations()
    {
        await using var container = new ServiceCollection().AddAppShell().AddScoped<InjectionPage>()
            .BuildServiceProvider(validateScopes: true);
        await using var window = new ShellWindow(container);
        await window.Navigation.PushAsync<InjectionPage>().WaitAsync(PageScopeNavigationFixture.Timeout);
        var borrowed = window.Section.CurrentPage.Should().BeOfType<InjectionPage>().Which.Session;
        var owner = window.Session;
        var links = window.Navigation.Links;
        links.MapRoute("/owner", static (_, _) => Task.FromResult(NavigationResult.Completed));
        links.Intercept = static (_, _) => ValueTask.FromResult(DeepLinkDecision.Reject);
        owner.RegisterForRestore(ShellPageTarget.ForRegistration<object>().WithRestoration("owner"));

        await borrowed.DisposeAsync();

        Action registerOnBorrowed = () => borrowed.RegisterForRestore(
            ShellPageTarget.ForRegistration<object>().WithRestoration("late"));
        Action duplicateOnOwner = () => owner.RegisterForRestore(
            ShellPageTarget.ForRegistration<object>().WithRestoration("owner"));
        registerOnBorrowed.Should().Throw<ObjectDisposedException>();
        duplicateOnOwner.Should().Throw<InvalidOperationException>();
        links.Matches(new Uri("/owner", UriKind.Relative)).Should().BeTrue();
        links.Intercept.Should().NotBeNull();
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void RegisterFactory(AppShellSession session, CollectionProbe probe)
    {
        var factory = new object();
        probe.Watch(factory);

        session.RegisterForRestore(ShellPageTarget.Create(_ => factory, static _ => new ContentPage())
            .WithRestoration("retained"));
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void RegisterInterceptor(ShellDeepLinks links, CollectionProbe probe)
    {
        var interceptor = new object();
        probe.Watch(interceptor);

        links.Intercept = (_, _) =>
        {
            GC.KeepAlive(interceptor);
            return ValueTask.FromResult(DeepLinkDecision.Allow);
        };
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void RegisterRoute(ShellDeepLinks links, CollectionProbe probe)
    {
        var route = new object();
        probe.Watch(route);

        links.MapScalar<int>("store://records/{id}", (_, _) =>
        {
            GC.KeepAlive(route);
            return Task.FromResult(NavigationResult.Completed);
        });
    }
}

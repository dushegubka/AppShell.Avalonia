namespace AppShell.Avalonia.Navigation.Registration;

using System.Diagnostics.CodeAnalysis;
using global::AppShell.Avalonia.Navigation.DeepLinks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Events;
using global::AppShell.Avalonia.Navigation.Groups;
using global::AppShell.Avalonia.Navigation.Session;
using global::AppShell.Avalonia.Navigation.Regions;
using global::AppShell.Avalonia.Overlays.Registration;

/// <summary>Registers shell sessions with DI-managed page scopes.</summary>
public static class AppShellServiceCollectionExtensions
{
    /// <summary>Registers an AppShell session per DI scope, typically one scope per window.</summary>
    /// <remarks>
    /// In Microsoft DI, the scopes created for pages resolve their own scoped services.
    /// Pass dependencies specific to the current window separately when a page needs them.
    /// </remarks>
    public static IServiceCollection AddAppShellSession(this IServiceCollection services)
    {
        services.TryAddScoped(static provider => new AppShellSession
        {
            RegistrationServices = provider,
            PageScopeFactory = provider.GetRequiredService<IServiceScopeFactory>()
        });
        services.TryAddSingleton<IReadOnlyDictionary<Type, AppShellPageMapping>>(static provider =>
            provider.GetServices<AppShellPageMapping>().ToDictionary(mapping => mapping.ViewModelType));
        services.TryAddScoped(static _ => new AppShellPageNavigationContext());
        services.TryAddSingleton(static _ => new NavigationEventOwners());
        services.TryAddScoped<IRegionNavigation>(static provider =>
            (provider.GetRequiredService<NavigationEventOwners>().Find(provider) ??
             (provider.GetRequiredService<AppShellPageNavigationContext>().Navigation as AppShellViewModelNavigation)?.Session ??
             provider.GetService<OverlayScopeContext>()?.Owner ??
             provider.GetRequiredService<AppShellSession>()).GetRegions().Context);
        services.TryAddScoped<INavigationEvents>(static provider =>
            (provider.GetRequiredService<NavigationEventOwners>().Find(provider) ??
             (provider.GetRequiredService<AppShellPageNavigationContext>().Navigation as AppShellViewModelNavigation)?.Session ??
             provider.GetService<OverlayScopeContext>()?.Owner ??
             provider.GetRequiredService<AppShellSession>()).NavigationEvents);
        services.TryAddScoped<IAppShellViewModelNavigation>(static provider =>
            provider.GetRequiredService<AppShellPageNavigationContext>().Navigation ??
            new AppShellViewModelNavigation(provider.GetService<OverlayScopeContext>()?.Owner ??
                                            provider.GetRequiredService<AppShellSession>(),
                provider.GetRequiredService<IReadOnlyDictionary<Type, AppShellPageMapping>>(),
                provider.GetServices<Action<ShellDeepLinks>>()));
        services.TryAddScoped(static provider =>
            provider.GetRequiredService<IAppShellViewModelNavigation>().DeepLinks());

        return services;
    }

    internal static AppShellViewModelNavigation? ForRegion(AppShellSession session)
    {
        var root = session.WindowSession;
        // A manually composed window can supply only an IServiceScopeFactory.
        // Resolve its shared registration table once, never a page from this temporary scope.
        using var lookup = root.RegistrationServices is null && root.PageServices is null
            ? root.PageScopeFactory?.CreateScope()
            : null;
        var services = root.RegistrationServices ?? root.PageServices ?? lookup?.ServiceProvider;
        if (services?.GetService<IReadOnlyDictionary<Type, AppShellPageMapping>>() is not { } mappings)
        {
            return null;
        }

        return new AppShellViewModelNavigation(session, mappings, services.GetServices<Action<ShellDeepLinks>>());
    }

    /// <summary>Resolves T once per navigation group. Each page keeps its own scope.</summary>
    public static IServiceCollection AddAppShellGroupState<
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)]
        T>(
        this IServiceCollection services) where T : class
    {
        services.TryAddKeyedScoped<T>(typeof(ShellGroupState<T>));
        return RegisterGroupState<T>(services);
    }

    public static IServiceCollection AddAppShellGroupState<T>(
        this IServiceCollection services, Func<IServiceProvider, T> factory) where T : class
    {
        ArgumentNullException.ThrowIfNull(factory);
        services.TryAddKeyedScoped<T>(typeof(ShellGroupState<T>), (provider, _) => factory(provider));
        return RegisterGroupState<T>(services);
    }

    private static IServiceCollection RegisterGroupState<T>(IServiceCollection services) where T : class
    {
        services.AddAppShellSession();
        services.TryAddScoped(static provider =>
        {
            var context = provider.GetRequiredService<AppShellPageNavigationContext>();
            var group = context.Group ?? throw new InvalidOperationException(ShellPageGroup.MissingGroup);
            return new ShellGroupState<T>(group, group.Resolve<T>());
        });
        return services;
    }

    /// <summary>Registers shell sessions and the application's ViewModel-to-page mappings.</summary>
    public static IServiceCollection AddAppShellSession(this IServiceCollection services,
        Action<AppShellPageRegistration> configurePages)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configurePages);
        configurePages(new AppShellPageRegistration(services));
        return services.AddAppShellSession();
    }
}

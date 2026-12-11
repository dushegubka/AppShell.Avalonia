namespace AppShell.Avalonia.Navigation;

using global::AppShell.Avalonia.Overlays;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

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
            PageScopeFactory = provider.GetRequiredService<IServiceScopeFactory>()
        });
        services.TryAddSingleton<IReadOnlyDictionary<Type, AppShellPageMapping>>(static provider =>
            provider.GetServices<AppShellPageMapping>().ToDictionary(mapping => mapping.ViewModelType));
        services.TryAddScoped(static _ => new AppShellPageNavigationContext());
        services.TryAddScoped<IAppShellViewModelNavigation>(static provider =>
            provider.GetRequiredService<AppShellPageNavigationContext>().Navigation ??
            new AppShellViewModelNavigation(provider.GetService<OverlayScopeContext>()?.Owner ??
                provider.GetRequiredService<AppShellSession>(),
                provider.GetRequiredService<IReadOnlyDictionary<Type, AppShellPageMapping>>()));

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

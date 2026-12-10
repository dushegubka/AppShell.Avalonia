namespace AppShell.Avalonia.Navigation;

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

        return services;
    }
}

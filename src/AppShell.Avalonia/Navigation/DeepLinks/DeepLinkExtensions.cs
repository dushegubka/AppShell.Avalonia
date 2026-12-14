namespace AppShell.Avalonia.Navigation.DeepLinks;

using Microsoft.Extensions.DependencyInjection;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Registration;

public static class DeepLinkExtensions
{
    public static Task<NavigationResult> OpenAsync(this INavigator navigation, Uri link,
        CancellationToken cancellationToken = default) => navigation.Links.OpenAsync(link, cancellationToken);

    public static IServiceCollection AddAppShellLinks(this IServiceCollection services,
        Action<ShellDeepLinks> configure)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configure);
        if (!services.Any(descriptor =>
                !descriptor.IsKeyedService && Equals(descriptor.ImplementationInstance, configure)))
        {
            services.AddSingleton(configure);
        }

        return services.AddAppShellSession();
    }
}

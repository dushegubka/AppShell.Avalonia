namespace AppShell.Avalonia.Navigation.DeepLinks;

using Microsoft.Extensions.DependencyInjection;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Registration;

public static class DeepLinkExtensions
{
    extension(INavigator navigation)
    {
        /// <summary>Opens a link and waits for the page to open or the form to close.</summary>
        public Task<NavigationResult> OpenAsync(Uri link, CancellationToken cancellationToken = default) =>
            navigation.Links.OpenAsync(link, cancellationToken);
    }

    extension(ShellDeepLinks links)
    {
        /// <summary>Resolve the URI without calling Intercept or opening its destination.
        /// A match does not imply access. Returns null when the URI cannot be resolved.</summary>
        public DeepLinkMatch? this[Uri link] => links.TryResolve(link, out var match) ? match : null;
    }

    extension(IServiceCollection services)
    {
        public IServiceCollection AddAppShellLinks(Action<ShellDeepLinks> configure)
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
}

namespace AppShell.Avalonia.Navigation.DeepLinks;

using Microsoft.Extensions.DependencyInjection;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Registration;

public static class DeepLinkExtensions
{
    private const string NoRouter = "This navigator does not provide a deep link router.";

    public static ShellDeepLinks DeepLinks(this IAppShellViewModelNavigation navigation) =>
        navigation is IDeepLinkSource source ? source.Links : throw new NotSupportedException(NoRouter);

    public static Task<NavigationResult> OpenAsync(this IAppShellViewModelNavigation navigation, Uri link,
        CancellationToken cancellationToken = default) => navigation.DeepLinks().OpenAsync(link, cancellationToken);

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

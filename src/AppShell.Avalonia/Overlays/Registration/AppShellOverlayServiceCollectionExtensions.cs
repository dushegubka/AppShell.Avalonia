namespace AppShell.Avalonia.Overlays.Registration;

using System.Diagnostics.CodeAnalysis;
using global::AppShell.Avalonia.Navigation.Registration;
using global::Avalonia.Controls;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using global::AppShell.Avalonia.Overlays.Results;

/// <summary>Registers a generated interactive overlay and its typed scoped dependencies.</summary>
public static class AppShellOverlayServiceCollectionExtensions
{
    /// <summary>Registers a view factory emitted by the overlay generator.</summary>
    public static IServiceCollection AddAppShellOverlay<
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)]
        TViewModel,
        TView, TInput, TResult>(this IServiceCollection services, Func<IServiceProvider, TViewModel, TView> createView)
        where TViewModel : class
        where TView : Control
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(createView);
        services.TryAddScoped(static _ => new NavigationScopeContext());
        services.TryAddScoped<OverlayContext<TInput, TResult>>(static provider =>
            provider.GetRequiredService<NavigationScopeContext>().GetOverlayData<TInput, TResult>());
        services.TryAddScoped<TViewModel>();
        services.TryAddScoped<TView>(provider => createView(provider, provider.GetRequiredService<TViewModel>()));
        return services;
    }
}

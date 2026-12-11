namespace AppShell.Avalonia.Overlays;

using System.Diagnostics.CodeAnalysis;
using global::AppShell.Avalonia.Navigation;
using global::Avalonia.Controls;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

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
        services.TryAddScoped(static _ => new OverlayScopeContext());
        services.TryAddScoped<OverlayContext<TInput, TResult>>(static provider =>
            provider.GetRequiredService<OverlayScopeContext>().GetData<TInput, TResult>());
        services.TryAddScoped<TViewModel>();
        services.TryAddScoped<TView>(provider => createView(provider, provider.GetRequiredService<TViewModel>()));
        return services;
    }
}

internal sealed class OverlayScopeContext
{
    private const string MissingOverlayContext =
        "Open the view through its registered AppShell overlay target to supply its input.";

    public AppShellSession? Owner { get; set; }
    public object? Data { get; set; }

    public OverlayContext<TInput, TResult> GetData<TInput, TResult>() =>
        Data as OverlayContext<TInput, TResult> ?? throw new InvalidOperationException(MissingOverlayContext);
}

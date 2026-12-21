namespace AppShell.Avalonia.Navigation.Registration;

using System.Diagnostics.CodeAnalysis;
using global::AppShell.Avalonia.Navigation.DeepLinks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Events;
using global::AppShell.Avalonia.Navigation.Groups;
using global::AppShell.Avalonia.Navigation.Session;
using global::AppShell.Avalonia.Navigation.Windows;
using global::AppShell.Avalonia.Overlays;
using global::AppShell.Avalonia.Overlays.Dialogs;
using global::AppShell.Avalonia.Overlays.Modals;
using global::AppShell.Avalonia.Overlays.BottomSheets;
using global::AppShell.Avalonia.Overlays.Toasts;
using global::AppShell.Avalonia.Overlays.Popups;
using global::AppShell.Avalonia.Overlays.Registration;

/// <summary>Registers shell sessions with DI-managed page scopes.</summary>
public static class AppShellServiceCollectionExtensions
{
    /// <summary>Register one window per scope. The generated AddAppShell also registers pages and overlays.</summary>
    public static IServiceCollection AddAppShellSession(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        RegisterSession(services);

        services.TryAddSingleton<IReadOnlyDictionary<Type, AppShellPageMapping>>(static provider =>
            provider.GetServices<AppShellPageMapping>().ToDictionary(mapping => mapping.ViewModelType));
        services.TryAddSingleton(provider => new PageTypeMappings(services,
            provider.GetRequiredService<IReadOnlyDictionary<Type, AppShellPageMapping>>().Values));
        services.TryAddSingleton(new WindowRegistrations(services));
        services.TryAddScoped(static _ => new AppShellPageNavigationContext());
        services.TryAddScoped<INavigator>(static provider => Owner(provider).Navigation);
        services.TryAddScoped<IBackNavigator>(static provider => provider.GetRequiredService<INavigator>());
        services.TryAddScoped<IPageNavigator>(static provider => provider.GetRequiredService<INavigator>());
        services.TryAddScoped<IPageResultNavigator>(static provider => provider.GetRequiredService<INavigator>());
        services.TryAddScoped<IOverlayServices>(static provider => provider.GetRequiredService<INavigator>().Overlays);
        services.TryAddScoped<INavigationEvents>(static provider => Owner(provider).NavigationEvents);
        services.TryAddScoped<IDialogService>(static provider => Owner(provider).Dialogs);
        services.TryAddScoped<IModalService>(static provider => Owner(provider).Modals);
        services.TryAddScoped<IPopupService>(static provider => Owner(provider).Popups);
        services.TryAddScoped<IBottomSheetService>(static provider => Owner(provider).BottomSheets);
        services.TryAddScoped<IToastService>(static provider => Owner(provider).Toasts);
        services.TryAddScoped(static provider => provider.GetRequiredService<INavigator>().Links);
        return services;
    }

    private static void RegisterSession(IServiceCollection services)
    {
        if (services.FirstOrDefault(static entry =>
                    !entry.IsKeyedService && entry.ServiceType == typeof(AppShellSessionRegistration))?
                .ImplementationInstance is AppShellSessionRegistration registration)
        {
            registration.Validate();
            return;
        }

        var registrations = services.Where(AppShellSessionRegistration.IsSession).ToArray();
        var existing = registrations.FirstOrDefault();
        if (registrations.Length > 1 || existing is not null &&
            existing is not { Lifetime: ServiceLifetime.Scoped, ImplementationFactory: not null })
        {
            throw new InvalidOperationException(AppShellSessionRegistration.InvalidRegistration);
        }

        // Decorate the window factory once. A child scope must never own its window.
        var factory = existing?.ImplementationFactory;
        var descriptor = ServiceDescriptor.Scoped(provider => ResolveSession(provider, factory));
        if (existing is null)
        {
            services.Add(descriptor);
        }
        else
        {
            services[services.IndexOf(existing)] = descriptor;
        }

        services.AddSingleton(new AppShellSessionRegistration(services, descriptor));
    }

    private static AppShellSession ResolveSession(IServiceProvider provider, Func<IServiceProvider, object>? factory)
    {
        var owner = provider.GetRequiredService<AppShellPageNavigationContext>().Window ??
                    provider.GetService<OverlayScopeContext>()?.Window;
        if (owner is not null)
        {
            return new AppShellSession(owner);
        }

        provider.GetRequiredService<AppShellSessionRegistration>().Validate();
        var window = factory is null
            ? new AppShellSession { PageScopeFactory = provider.GetRequiredService<IServiceScopeFactory>() }
            : (AppShellSession)factory(provider);
        provider.GetService<WindowSessionOptions>()?.Apply(window);
        window.Context.RegistrationServices = provider;
        return window;
    }

    private static NavigationContext Owner(IServiceProvider provider) =>
        provider.GetRequiredService<AppShellPageNavigationContext>().Owner ??
        provider.GetService<OverlayScopeContext>()?.Owner ??
        ResolveRegisteredSession(provider).Context;

    internal static AppShellSession ResolveRegisteredSession(IServiceProvider provider)
    {
        provider.GetRequiredService<AppShellSessionRegistration>().Validate();
        return provider.GetRequiredService<AppShellSession>();
    }

    internal static IReadOnlyDictionary<Type, AppShellPageMapping>? GetMappings(NavigationContext context)
    {
        var root = context.WindowSession;
        if (GetPageRegistrationProvider(root) is { } pageProvider)
        {
            return pageProvider.GetService<IReadOnlyDictionary<Type, AppShellPageMapping>>();
        }

        using var lookup = root.RegistrationServices is null && root.PageServices is null
            ? root.PageScopeFactory?.CreateScope()
            : null;
        var provider = root.RegistrationServices ?? root.PageServices ?? lookup?.ServiceProvider;
        return provider?.GetService<IReadOnlyDictionary<Type, AppShellPageMapping>>();
    }

    internal static PageTypeMappings? GetPageTypeMappings(NavigationContext context) =>
        GetPageRegistrationProvider(context.WindowSession)?.GetService<PageTypeMappings>();

    private static IServiceProvider? GetPageRegistrationProvider(NavigationContext root)
    {
        if (root.PageScopeFactory is not { } scopeFactory)
        {
            return InspectablePageProvider(root.PageServices);
        }

        if (root.RegistrationServices is { } provider &&
            ReferenceEquals(scopeFactory, provider.GetService<IServiceScopeFactory>()))
        {
            return provider;
        }

        return InspectablePageProvider(scopeFactory);
    }

    private static IServiceProvider? InspectablePageProvider(object? source)
    {
        if (source is not IServiceProvider provider)
        {
            return null;
        }

        // Microsoft DI exposes the inspection service even when the scope factory is the provider.
        var inspection = source as IServiceProviderIsService;
        if (inspection is null && provider is IKeyedServiceProvider)
        {
            inspection = provider.GetService<IServiceProviderIsService>();
        }

        return inspection?.IsService(typeof(PageTypeMappings)) == true ? provider : null;
    }

    internal static void ConfigureLinks(NavigationContext context, ShellDeepLinks links)
    {
        var root = context.WindowSession;
        using var lookup = root.RegistrationServices is null && root.PageServices is null
            ? root.PageScopeFactory?.CreateScope()
            : null;
        var provider = root.RegistrationServices ?? root.PageServices ?? lookup?.ServiceProvider;
        if (provider is null)
        {
            return;
        }

        foreach (var configure in provider.GetServices<Action<ShellDeepLinks>>())
        {
            configure(links);
        }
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

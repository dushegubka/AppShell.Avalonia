namespace AppShell.Avalonia.Navigation.Registration;

using global::Avalonia.Controls;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Windows;
using DeepLinks;
using global::AppShell.Avalonia.Overlays.Modals;

/// <summary>Application-specific registrations applied after generated pages, overlays and links.</summary>
public sealed class AppShellBuilder
{
    private readonly IServiceCollection _services;
    private readonly WindowSessionOptions _defaults;

    public AppShellBuilder(IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        _services = services;
        _defaults = services.FirstOrDefault(static item =>
                item.ServiceType == typeof(WindowSessionOptions) && !item.IsKeyedService)?.ImplementationInstance
            as WindowSessionOptions ?? new WindowSessionOptions();
        services.TryAddSingleton(_defaults);
    }

    /// <summary>Default waiting limit for each window session created by AddAppShell.</summary>
    public int MaxPendingNavigations
    {
        get => _defaults.MaxPendingNavigations;
        set => _defaults.MaxPendingNavigations = value;
    }

    /// <summary>Default modal presentation inherited by newly created windows.</summary>
    public ModalPresentation DefaultModalPresentation
    {
        get => _defaults.DefaultModalPresentation;
        set => _defaults.DefaultModalPresentation = value;
    }

    /// <summary>Default visible duration for text toasts in each new window.</summary>
    public TimeSpan DefaultToastDuration
    {
        get => _defaults.DefaultToastDuration;
        set => _defaults.DefaultToastDuration = value;
    }

    /// <summary>Register the window if necessary and override defaults for OpenShellWindowAsync&lt;TWindow&gt;.
    /// Settings for the same window type are applied in registration order.
    /// Each opened window receives its own scope and session.</summary>
    public AppShellBuilder ForWindow<
        [System.Diagnostics.CodeAnalysis.DynamicallyAccessedMembers(
            System.Diagnostics.CodeAnalysis.DynamicallyAccessedMemberTypes.PublicConstructors)]
        TWindow>(Action<WindowSessionOptions> configure) where TWindow : Window
    {
        ArgumentNullException.ThrowIfNull(configure);
        WindowRegistrations.Validate<TWindow>(_services);

        var key = typeof(TWindow);
        var existing = _services.LastOrDefault(item =>
            item.IsKeyedService && item.ServiceType == typeof(WindowSessionOptions) && Equals(item.ServiceKey, key));
        var options = existing?.KeyedImplementationInstance is WindowSessionOptions previous
            ? previous.Copy()
            : new WindowSessionOptions(_defaults);
        configure(options);
        _services.TryAddScoped<TWindow>();

        var descriptor = ServiceDescriptor.KeyedSingleton(key, options);
        if (existing is null)
        {
            _services.Add(descriptor);
        }
        else
        {
            _services[_services.IndexOf(existing)] = descriptor;
        }

        return this;
    }

    public AppShellBuilder AddGroupState<
        [System.Diagnostics.CodeAnalysis.DynamicallyAccessedMembers(
            System.Diagnostics.CodeAnalysis.DynamicallyAccessedMemberTypes.PublicConstructors)]
        T>() where T : class
    {
        _services.AddAppShellGroupState<T>();
        return this;
    }

    public AppShellBuilder AddLinks(Action<ShellDeepLinks> configure)
    {
        _services.AddAppShellLinks(configure);
        return this;
    }
}

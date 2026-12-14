namespace AppShell.Avalonia.Navigation.Registration;

using Microsoft.Extensions.DependencyInjection;
using DeepLinks;

/// <summary>Application-specific registrations applied after generated pages, overlays and links.</summary>
public sealed class AppShellBuilder
{
    private readonly IServiceCollection _services;

    public AppShellBuilder(IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        _services = services;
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

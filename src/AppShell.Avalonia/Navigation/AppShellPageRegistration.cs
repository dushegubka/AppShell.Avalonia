namespace AppShell.Avalonia.Navigation;

using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

using global::Avalonia.Controls;

/// <summary>Registers which page to open for a ViewModel type.</summary>
public sealed class AppShellPageRegistration
{
    private const string DuplicateMapping = "A page is already mapped to the ViewModel type '{0}'.";
    private readonly IServiceCollection _services;

    internal AppShellPageRegistration(IServiceCollection services)
    {
        _services = services;
    }

    /// <summary>Maps the types and adds scoped DI registrations for types not yet registered.</summary>
    /// <param name="fromInstance">
    /// Optional factory that creates a fresh page for an existing ViewModel. AppShell owns that page's disposal.
    /// Avalonia uses its data templates if the factory is omitted.
    /// </param>
    public void Map<
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TViewModel,
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TPage>(
        Func<TViewModel, TPage>? fromInstance = null)
        where TViewModel : class
        where TPage : Page
    {
        var viewModelType = typeof(TViewModel);
        if (_services.Any(descriptor => descriptor.ServiceType == typeof(AppShellPageMapping) &&
            descriptor.ImplementationInstance is AppShellPageMapping mapping && mapping.ViewModelType == viewModelType))
        {
            throw new InvalidOperationException(string.Format(DuplicateMapping, viewModelType));
        }

        Func<object, Page>? factory = fromInstance is null ? null : model => fromInstance((TViewModel)model);
        _services.TryAddScoped<TViewModel>();
        _services.TryAddScoped<TPage>();
        _services.AddSingleton(new AppShellPageMapping(viewModelType, typeof(TPage), factory));
    }
}

internal sealed class AppShellPageMapping
{
    public AppShellPageMapping(Type viewModelType, Type pageType, Func<object, Page>? fromInstance)
    {
        ViewModelType = viewModelType;
        PageType = pageType;
        FromInstance = fromInstance;
    }

    public Type ViewModelType { get; }
    public Type PageType { get; }
    public Func<object, Page>? FromInstance { get; }
}

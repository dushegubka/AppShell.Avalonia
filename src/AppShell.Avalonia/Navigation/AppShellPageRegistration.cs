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
        Func<object, Page>? factory = fromInstance is null ? null : model => fromInstance((TViewModel)model);
        AddMapping(new AppShellPageMapping(typeof(TViewModel), typeof(TPage), factory));
        _services.TryAddScoped<TViewModel>();
        _services.TryAddScoped<TPage>();
    }

    /// <summary>Maps a page factory that receives its ViewModel and the page's service provider.</summary>
    /// <param name="createPage">
    /// Creates a fresh page outside the DI container. AppShell owns the page while DI owns services obtained from the provider.
    /// </param>
    public void MapWithPageScope<
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TViewModel, TPage>(
        Func<IServiceProvider, TViewModel, TPage> createPage)
        where TViewModel : class
        where TPage : Page
    {
        ArgumentNullException.ThrowIfNull(createPage);
        AddMapping(new AppShellPageMapping(typeof(TViewModel), typeof(TPage), fromInstance: null)
        {
            FromScopedInstance = (services, model) => createPage(services, (TViewModel)model)
        });
        _services.TryAddScoped<TViewModel>();
        _services.TryAddScoped<TPage>(services => createPage(services, services.GetRequiredService<TViewModel>()));
    }

    private void AddMapping(AppShellPageMapping newMapping)
    {
        var viewModelType = newMapping.ViewModelType;
        if (_services.Any(descriptor => descriptor.ServiceType == typeof(AppShellPageMapping) &&
            descriptor.ImplementationInstance is AppShellPageMapping mapping && mapping.ViewModelType == viewModelType))
        {
            throw new InvalidOperationException(string.Format(DuplicateMapping, viewModelType));
        }

        _services.AddSingleton(newMapping);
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
    public Func<IServiceProvider, object, Page>? FromScopedInstance { get; init; }
}

namespace AppShell.Avalonia.Navigation.Registration;

using global::AppShell.Avalonia.Navigation.Pages;
using State;
using System.Diagnostics.CodeAnalysis;
using global::Avalonia.Controls;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

/// <summary>Registers which page to open for a ViewModel type.</summary>
public sealed class AppShellPageRegistration
{
    private const string DuplicateMapping = "A page is already mapped to the ViewModel type '{0}'.";

    private const string MismatchedTarget =
        "The generated page target and page registration must use the same ViewModel type.";

    private readonly IServiceCollection _services;

    internal AppShellPageRegistration(IServiceCollection services)
    {
        _services = services;
    }

    /// <summary>Maps the types and adds scoped DI registrations for types not yet registered.</summary>
    /// <param name="fromInstance">
    /// Optional factory for an existing ViewModel. The caller owns that ViewModel, and AppShell disposes the fresh page.
    /// Avalonia uses its data templates if the factory is omitted.
    /// </param>
    public void Map<
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)]
        TViewModel,
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)]
        TPage>(
        Func<TViewModel, TPage>? fromInstance = null)
        where TViewModel : class
        where TPage : Page
    {
        Func<object, Page>? factory = fromInstance is null ? null : viewModel => fromInstance((TViewModel)viewModel);
        var pageService = ServiceDescriptor.Scoped<TPage, TPage>();
        AddMapping(new AppShellPageMapping(typeof(TViewModel), pageService, factory));
        _services.TryAddScoped<TViewModel>();
        _services.TryAdd(pageService);
    }

    /// <summary>Maps a page factory that receives its ViewModel and the page's service provider.</summary>
    /// <param name="createPage">
    /// Creates a fresh page outside the DI container. AppShell disposes the page. Services belong to the supplying
    /// DI scope. PageScopeFactory creates a scope per opening, while PageServices borrows the application's provider.
    /// </param>
    public void MapWithPageScope<
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)]
        TViewModel, TPage>(
        Func<IServiceProvider, TViewModel, TPage> createPage)
        where TViewModel : class
        where TPage : Page
    {
        RegisterScopedPage(createPage, target: null);
    }

    /// <summary>Registers the exact generated address, so custom factories for the same ViewModel remain independent.</summary>
    public void MapWithPageScope<
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)]
        TViewModel, TPage>(
        ShellPageTarget target, Func<IServiceProvider, TViewModel, TPage> createPage)
        where TViewModel : class
        where TPage : Page
    {
        ArgumentNullException.ThrowIfNull(target);
        CheckTarget<TViewModel>(target.ViewModelType);
        RegisterScopedPage(createPage, target);
    }

    /// <summary>Registers a generated page with a typed input.</summary>
    public void MapWithPageScope<
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)]
        TViewModel, TPage, TInput>(
        ShellPageTarget<TInput> target, Func<IServiceProvider, TViewModel, TPage> createPage)
        where TViewModel : class
        where TPage : Page
    {
        ArgumentNullException.ThrowIfNull(target);
        CheckTarget<TViewModel>(target.ViewModelType);
        RegisterScopedPage(createPage, target);
        RegisterPageContext<PageContext<TInput>>();
    }

    /// <summary>Registers a generated page with typed input and a typed result.</summary>
    public void MapWithPageScope<
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)]
        TViewModel, TPage, TInput, TResult>(
        ShellPageTarget<TInput, TResult> target, Func<IServiceProvider, TViewModel, TPage> createPage)
        where TViewModel : class
        where TPage : Page
    {
        ArgumentNullException.ThrowIfNull(target);
        CheckTarget<TViewModel>(target.ViewModelType);
        RegisterScopedPage(createPage, target, requiresResultContext: true);
        RegisterPageContext<PageContext<TInput, TResult>>();
    }

    private static void CheckTarget<TViewModel>(Type viewModelType)
    {
        if (viewModelType != typeof(TViewModel))
        {
            throw new ArgumentException(MismatchedTarget, nameof(viewModelType));
        }
    }

    private void RegisterPageContext<TContext>() where TContext : class =>
        _services.TryAddScoped(static services =>
            services.GetRequiredService<NavigationScopeContext>().GetData<TContext>());

    private void RegisterScopedPage<
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)]
        TViewModel, TPage>(
        Func<IServiceProvider, TViewModel, TPage> createPage, object? target, bool requiresResultContext = false)
        where TViewModel : class
        where TPage : Page
    {
        ArgumentNullException.ThrowIfNull(createPage);
        var pageService =
            ServiceDescriptor.Scoped<TPage>(services =>
                createPage(services, services.GetRequiredService<TViewModel>()));
        var mapping = new AppShellPageMapping(typeof(TViewModel), pageService, fromInstance: null)
        {
            FromScopedInstance = (services, viewModel) => createPage(services, (TViewModel)viewModel),
            Target = target,
            RequiresResultContext = requiresResultContext
        };
        AddMapping(mapping);
        _services.TryAddScoped<TViewModel>();
        // One view type may be shared by different ViewModels. Keep DI ownership per mapping.
        _services.AddKeyedScoped<TPage>(mapping, (services, _) =>
        {
            var viewModel = services.GetRequiredService<TViewModel>();
            var page = createPage(services, viewModel);
            if (target is IReplayTarget { Persistence.ViewModelState: not null })
            {
                services.GetRequiredService<NavigationScopeContext>().RememberRestorableViewModel(mapping, viewModel);
            }

            return page;
        });
        _services.TryAdd(pageService);
    }

    private void AddMapping(AppShellPageMapping newMapping)
    {
        var viewModelType = newMapping.ViewModelType;
        if (_services.Any(descriptor => descriptor.ServiceType == typeof(AppShellPageMapping) &&
                                        descriptor.ImplementationInstance is AppShellPageMapping mapping &&
                                        mapping.ViewModelType == viewModelType))
        {
            throw new InvalidOperationException(string.Format(DuplicateMapping, viewModelType));
        }

        _services.AddSingleton(newMapping);
    }
}

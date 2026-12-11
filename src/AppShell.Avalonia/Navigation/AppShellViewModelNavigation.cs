namespace AppShell.Avalonia.Navigation;

using System.Runtime.CompilerServices;

internal sealed class AppShellViewModelNavigation : IAppShellViewModelNavigation
{
    private readonly AppShellSession _session;
    private readonly IReadOnlyDictionary<Type, AppShellPageMapping> _mappings;

    public AppShellViewModelNavigation(AppShellSession session, IReadOnlyDictionary<Type, AppShellPageMapping> mappings)
    {
        _session = session;
        _mappings = mappings;
    }

    public Task<NavigationResult> PushViewModelAsync<TViewModel>(CancellationToken cancellationToken = default)
        where TViewModel : class => PushTypeAsync<TViewModel>(null, cancellationToken);

    [OverloadResolutionPriority(-1)]
    public Task<NavigationResult> PushViewModelAsync<TViewModel>(ShellPageOptions options,
        CancellationToken cancellationToken = default)
        where TViewModel : class => PushTypeAsync<TViewModel>(options, cancellationToken);

    private Task<NavigationResult> PushTypeAsync<TViewModel>(ShellPageOptions? options, CancellationToken cancellationToken)
        where TViewModel : class
    {
        if (cancellationToken.IsCancellationRequested)
        {
            return Task.FromCanceled<NavigationResult>(cancellationToken);
        }

        return _mappings.TryGetValue(typeof(TViewModel), out var mapping)
            ? _session.PushRegisteredPageAsync(mapping.PageType, cancellationToken, this, options)
            : Task.FromResult(NavigationResult.UnknownPage);
    }

    public Task<NavigationResult> PushViewModelAsync(object viewModel, CancellationToken cancellationToken = default) =>
        PushInstanceAsync(viewModel, null, cancellationToken);

    [OverloadResolutionPriority(-1)]
    public Task<NavigationResult> PushViewModelAsync(object viewModel, ShellPageOptions options,
        CancellationToken cancellationToken = default) => PushInstanceAsync(viewModel, options, cancellationToken);

    private Task<NavigationResult> PushInstanceAsync(object viewModel, ShellPageOptions? options,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(viewModel);
        _mappings.TryGetValue(viewModel.GetType(), out var mapping);
        if (mapping?.FromScopedInstance is { } scopedFactory)
        {
            return _session.PushScopedMappedPageAsync(services => scopedFactory(services, viewModel), this,
                cancellationToken, options);
        }

        if (mapping?.FromInstance is not { } factory)
        {
            return _session.Navigation.PushAsync(new ShellPageRequest(viewModel) { Options = options }, cancellationToken);
        }

        var request = new ShellPageRequest(token =>
        {
            token.ThrowIfCancellationRequested();
            return ValueTask.FromResult(new ShellPageContent(factory(viewModel)));
        }) { Options = options };

        return _session.PushMappedPageAsync(request, cancellationToken);
    }
}

internal sealed class AppShellPageNavigationContext
{
    public IAppShellViewModelNavigation? Navigation { get; set; }
}

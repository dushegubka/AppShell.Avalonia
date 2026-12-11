namespace AppShell.Avalonia.Navigation;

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
        where TViewModel : class
    {
        if (cancellationToken.IsCancellationRequested)
        {
            return Task.FromCanceled<NavigationResult>(cancellationToken);
        }

        return _mappings.TryGetValue(typeof(TViewModel), out var mapping)
            ? _session.PushRegisteredPageAsync(mapping.PageType, cancellationToken, this)
            : Task.FromResult(NavigationResult.UnknownPage);
    }

    public Task<NavigationResult> PushViewModelAsync(object viewModel, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(viewModel);
        _mappings.TryGetValue(viewModel.GetType(), out var mapping);
        if (mapping?.FromScopedInstance is { } scopedFactory)
        {
            return _session.PushScopedMappedPageAsync(services => scopedFactory(services, viewModel), this,
                cancellationToken);
        }

        if (mapping?.FromInstance is not { } factory)
        {
            return _session.Navigation.PushAsync(new ShellPageRequest(viewModel), cancellationToken);
        }

        var request = new ShellPageRequest(token =>
        {
            token.ThrowIfCancellationRequested();
            return ValueTask.FromResult(new ShellPageContent(factory(viewModel)));
        });

        return _session.PushMappedPageAsync(request, cancellationToken);
    }
}

internal sealed class AppShellPageNavigationContext
{
    public IAppShellViewModelNavigation? Navigation { get; set; }
}

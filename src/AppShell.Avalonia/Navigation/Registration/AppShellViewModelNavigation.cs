namespace AppShell.Avalonia.Navigation.Registration;

using System.Runtime.CompilerServices;
using global::AppShell.Avalonia.Navigation.DeepLinks;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Results;
using global::AppShell.Avalonia.Navigation.Session;

internal sealed class AppShellViewModelNavigation : IAppShellViewModelNavigation, IDeepLinkSource
{
    private readonly AppShellSession _session;
    private readonly IReadOnlyDictionary<Type, AppShellPageMapping> _mappings;

    private readonly IEnumerable<Action<ShellDeepLinks>> _configureLinks;

    internal AppShellSession Session => _session;
    public ShellDeepLinks Links => _session.GetLinks(this, _configureLinks);

    public AppShellViewModelNavigation(AppShellSession session, IReadOnlyDictionary<Type, AppShellPageMapping> mappings,
        IEnumerable<Action<ShellDeepLinks>> configureLinks)
    {
        _session = session;
        _mappings = mappings;
        _configureLinks = configureLinks;
    }

    public Task<NavigationResult> PushViewModelAsync<TViewModel>(CancellationToken cancellationToken = default)
        where TViewModel : class => PushTypeAsync<TViewModel>(null, cancellationToken);

    [OverloadResolutionPriority(-1)]
    public Task<NavigationResult> PushViewModelAsync<TViewModel>(ShellPageOptions options,
        CancellationToken cancellationToken = default)
        where TViewModel : class => PushTypeAsync<TViewModel>(options, cancellationToken);

    private Task<NavigationResult> PushTypeAsync<TViewModel>(ShellPageOptions? options,
        CancellationToken cancellationToken)
        where TViewModel : class
    {
        if (cancellationToken.IsCancellationRequested)
        {
            return Task.FromCanceled<NavigationResult>(cancellationToken);
        }

        if (!_mappings.TryGetValue(typeof(TViewModel), out var mapping))
        {
            return Task.FromResult(_session.Reject(NavigationResult.UnknownPage));
        }

        return mapping.Target is null
            ? _session.PushRegisteredPageAsync(mapping.PageType, cancellationToken, this, options)
            : Task.FromResult(_session.Reject(NavigationResult.InputRequired));
    }

    public Task<NavigationResult> PushViewModelAsync(object viewModel, CancellationToken cancellationToken = default) =>
        PushInstanceAsync(viewModel, null, cancellationToken);

    [OverloadResolutionPriority(-1)]
    public Task<NavigationResult> PushViewModelAsync(object viewModel, ShellPageOptions options,
        CancellationToken cancellationToken = default) => PushInstanceAsync(viewModel, options, cancellationToken);

    public Task<NavigationResult> PushAsync<TInput>(ShellPageTarget<TInput> target, TInput input,
        ShellPageOptions? options = null, CancellationToken cancellationToken = default)
        => OpenTargetAsync(target, input, options, PageOperation.Push, cancellationToken);

    public Task<NavigationResult> ReplaceStackAsync<TInput>(ShellPageTarget<TInput> target, TInput input,
        ShellPageOptions? options = null, CancellationToken cancellationToken = default)
        => OpenTargetAsync(target, input, options, PageOperation.ReplaceStack, cancellationToken);

    private Task<NavigationResult> OpenTargetAsync<TInput>(ShellPageTarget<TInput> target, TInput input,
        ShellPageOptions? options, PageOperation operation, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(target);
        if (cancellationToken.IsCancellationRequested)
        {
            return Task.FromCanceled<NavigationResult>(cancellationToken);
        }

        if (FindTarget(target.ViewModelType, target) is not { } mapping)
        {
            return Task.FromResult(_session.Reject(NavigationResult.UnknownPage));
        }

        var request = PageRequestFactory.Registered(_session, mapping.PageType, this, options,
            new ShellPageInput<TInput>(input));
        return PageOpening.OpenAsync(_session, request, cancellationToken, operation: operation, source: PageSource.Di);
    }

    public async Task<NavigationResult> PushAsync<TInput, TResult>(ShellPageTarget<TInput, TResult> target,
        TInput input,
        ShellPageOptions? options = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(target);
        cancellationToken.ThrowIfCancellationRequested();

        if (FindTarget(target.ViewModelType, target) is not { } mapping)
        {
            return _session.Reject(NavigationResult.UnknownPage);
        }

        var opening = await _session.OpenRegisteredForResultAsync<TInput, TResult>(
            mapping.PageType, input, this, options, cancellationToken).ConfigureAwait(false);
        return opening.Status;
    }

    public async Task<ShellPageResult<TResult>> PushForResultAsync<TInput, TResult>(
        ShellPageTarget<TInput, TResult> target,
        TInput input, ShellPageOptions? options = null, CancellationToken openingCancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(target);
        openingCancellationToken.ThrowIfCancellationRequested();

        if (FindTarget(target.ViewModelType, target) is not { } mapping)
        {
            return new ShellPageResult<TResult>.NotOpened(_session.Reject(NavigationResult.UnknownPage));
        }

        var opening = await _session.OpenRegisteredForResultAsync<TInput, TResult>(
            mapping.PageType, input, this, options, openingCancellationToken).ConfigureAwait(false);
        return await opening.Completion.ConfigureAwait(false);
    }

    private AppShellPageMapping? FindTarget(Type viewModelType, object target) =>
        _mappings.TryGetValue(viewModelType, out var mapping) && ReferenceEquals(mapping.Target, target)
            ? mapping
            : null;

    private Task<NavigationResult> PushInstanceAsync(object viewModel, ShellPageOptions? options,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(viewModel);
        _mappings.TryGetValue(viewModel.GetType(), out var mapping);
        if (mapping?.RequiresResultContext == true)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(_session.Reject(NavigationResult.InputRequired));
        }

        if (mapping?.FromScopedInstance is { } scopedFactory)
        {
            return _session.PushScopedMappedPageAsync(services => scopedFactory(services, viewModel), this,
                cancellationToken, options);
        }

        if (mapping?.FromInstance is not { } factory)
        {
            return _session.Navigation.PushAsync(new ShellPageRequest(viewModel) { Options = options },
                cancellationToken);
        }

        var request = new ShellPageRequest(token =>
        {
            token.ThrowIfCancellationRequested();
            return ValueTask.FromResult(new ShellPageContent(factory(viewModel)));
        }) { Options = options };

        return _session.PushMappedPageAsync(request, cancellationToken);
    }
}

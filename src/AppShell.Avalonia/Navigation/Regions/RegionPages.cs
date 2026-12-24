namespace AppShell.Avalonia.Navigation.Regions;

using Contracts;
using global::Avalonia.Logging;
using Pages;
using Registration;
using Results;
using Session;
using State;

/// <summary>Resolves the target at opening time, once the owning window is known.</summary>
internal sealed class RegionPages
{
    private const string ExternalViewModelCannotReplay =
        "AppShell cannot save or reopen a page opened with an existing '{ViewModelType}' instance. Open it through its page target or ViewModel type.";

    private readonly NavigationRegion _region;
    private Lazy<IReadOnlyDictionary<Type, AppShellPageMapping>?> _registrations;
    private readonly Lazy<PageTypeMappings?> _pageTypeMappings;
    private NavigationContext Context => _region.Session;

    internal RegionPages(NavigationRegion region)
    {
        _region = region;
        _registrations = new(() => AppShellServiceCollectionExtensions.GetMappings(region.Session));
        _pageTypeMappings = new(() => AppShellServiceCollectionExtensions.GetPageTypeMappings(region.Session));
    }

    private AppShellPageMapping? Find(Type type) =>
        Volatile.Read(ref _registrations).Value?.GetValueOrDefault(type);

    internal void InitializeMappings(IReadOnlyDictionary<Type, AppShellPageMapping> mappings)
    {
        var current = Volatile.Read(ref _registrations);
        if (!current.IsValueCreated)
        {
            // Reuse metadata from the actual page scope when its factory could not provide it up front.
            Interlocked.CompareExchange(ref _registrations, new Lazy<IReadOnlyDictionary<Type, AppShellPageMapping>?>(
                mappings), current);
        }
    }

    internal bool Owns(AppShellPageMapping mapping) =>
        ReferenceEquals(Find(mapping.ViewModelType), mapping);

    internal async Task<NavigationResult> OpenTargetAsync(ShellPageTarget target, PageOptions? options,
        PageOperation operation, CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(target);
        options?.Validate(operation);
        var admission = await _region.WaitForHostAsync(token).ConfigureAwait(false);
        if (admission != NavigationResult.Completed)
        {
            return admission;
        }

        var request = CreateRequest(target, options);
        return request is null
            ? Context.Reject(NavigationResult.UnknownPage)
            : await PageOpening.OpenAsync(Context, request, token, operation: operation,
                source: Source(request)).ConfigureAwait(false);
    }

    internal ShellPageRequest? CreateRequest(ShellPageTarget target,
        PageOptions? options)
    {
        if (Find(target.ViewModelType) is { } mapping && ReferenceEquals(mapping.Target, target))
        {
            return PageRequestFactory.Registered(Context, mapping, options, null);
        }

        if (target.Factory is not { } factory)
        {
            return null;
        }

        ((IReplayTarget)target).FreezePersistence();
        return new ShellPageRequest(_ => ValueTask.FromResult(factory(target, _region)))
        {
            Options = options,
            Destination = target.Identity
        };
    }

    internal static PageSource Source(ShellPageRequest request) =>
        request.Destination is AppShellPageMapping ? PageSource.Di : PageSource.MappingFactory;

    internal async Task<NavigationResult> OpenPageAsync(Type pageType, PageOptions? options, CancellationToken token)
    {
        options?.Validate();
        var admission = await _region.WaitForHostAsync(token).ConfigureAwait(false);
        if (admission != NavigationResult.Completed)
        {
            return admission;
        }

        AppShellPageMapping? mapping = null;
        var pageTypeMappings = Context.AttachedShell is not null ? _pageTypeMappings.Value : null;
        var selection = pageTypeMappings?.Select(pageType, _region, out mapping) ?? NavigationResult.Completed;
        if (selection != NavigationResult.Completed)
        {
            return Context.Reject(selection);
        }

        var request = mapping is null
            ? PageRequestFactory.Registered(Context, pageType, options, lookupInScope: pageTypeMappings is null)
            : PageRequestFactory.Registered(Context, mapping, options, null);
        return await PageOpening.OpenAsync(Context, request, token, source: PageSource.Di).ConfigureAwait(false);
    }

    internal async Task<NavigationResult> OpenViewModelAsync(Type viewModelType, PageOptions? options,
        CancellationToken token)
    {
        options?.Validate();
        var admission = await _region.WaitForHostAsync(token).ConfigureAwait(false);
        if (admission != NavigationResult.Completed)
        {
            return admission;
        }

        if (Find(viewModelType) is not { } mapping)
        {
            return Context.Reject(NavigationResult.UnknownPage);
        }

        if (mapping.Target is not null and not ShellPageTarget)
        {
            return Context.Reject(NavigationResult.InputRequired);
        }

        var request = PageRequestFactory.Registered(Context, mapping, options, null);
        return await PageOpening.OpenAsync(Context, request, token, source: PageSource.Di).ConfigureAwait(false);
    }

    internal async Task<NavigationResult> OpenInstanceAsync(object viewModel, PageOptions? options, string? title,
        Func<CancellationToken, ValueTask<bool>>? canLeave, CancellationToken token)
    {
        ShellPageRequest.ValidateContent(viewModel);
        options?.Validate();
        var admission = await _region.WaitForHostAsync(token).ConfigureAwait(false);
        if (admission != NavigationResult.Completed)
        {
            return admission;
        }

        var viewModelType = viewModel.GetType();
        var mapping = Find(viewModelType);
        if (mapping?.RequiresResultContext == true)
        {
            return Context.Reject(NavigationResult.InputRequired);
        }

        if (mapping?.Target is IReplayTarget { Persistence: not null })
        {
            Logger.TryGet(LogEventLevel.Warning, LogArea.Control)
                ?.Log(_region, ExternalViewModelCannotReplay, viewModelType);
        }

        ShellPageRequest request;
        var source = PageSource.MappingFactory;
        if (mapping?.FromScopedInstance is { } scopedFactory)
        {
            request = PageRequestFactory.Mapped(Context, viewModel, scopedFactory, options,
                destination: mapping, title: title, canLeave: canLeave);
        }
        else if (mapping?.FromInstance is { } factory)
        {
            request = new ShellPageRequest(_ => ValueTask.FromResult(
                new ShellPageContent(factory(viewModel), title, CanLeaveAsync: canLeave)))
            {
                Options = options,
                Destination = mapping
            };
        }
        else
        {
            source = PageSource.Request;
            request = new ShellPageRequest(new ShellPageContent(viewModel, title, CanLeaveAsync: canLeave))
                { Options = options, Destination = viewModelType };
        }

        return await PageOpening.OpenAsync(Context, request, token, source: source).ConfigureAwait(false);
    }

    internal async Task<NavigationResult> OpenAsync<TInput>(ShellPageTarget<TInput> target, TInput input,
        PageOptions? options, PageOperation operation, CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(target);
        options?.Validate(operation);
        var admission = await _region.WaitForHostAsync(token).ConfigureAwait(false);
        if (admission != NavigationResult.Completed)
        {
            return admission;
        }

        var request = CreateRequest(target, new PageContext<TInput>(input), options);
        return request is null
            ? Context.Reject(NavigationResult.UnknownPage)
            : await PageOpening.OpenAsync(Context, request, token, operation: operation,
                source: Source(request)).ConfigureAwait(false);
    }

    internal ShellPageRequest? CreateRequest<TInput>(ShellPageTarget<TInput> target,
        PageContext<TInput> data, PageOptions? options)
    {
        if (Find(target.ViewModelType) is { } mapping && ReferenceEquals(mapping.Target, target))
        {
            return PageRequestFactory.Registered(Context, mapping, options, data);
        }

        if (target.Factory is not { } factory)
        {
            return null;
        }

        ((IReplayTarget)target).FreezePersistence();
        return new ShellPageRequest(_ => ValueTask.FromResult(factory(target, _region, data)))
        {
            Options = options,
            Destination = target.Identity
        };
    }

    internal async Task<(NavigationResult Status, Task<ShellPageResult<TResult>> Completion)>
        OpenResultAsync<TInput, TResult>(ShellPageTarget<TInput, TResult> target, TInput input,
            PageOptions? options, CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(target);
        options?.Validate(withResult: true);
        var admission = await _region.WaitForHostAsync(token).ConfigureAwait(false);
        if (admission != NavigationResult.Completed)
        {
            return NotOpened(admission);
        }

        if (Find(target.ViewModelType) is { } mapping && ReferenceEquals(mapping.Target, target))
        {
            return await Context.Navigator.OpenRegisteredForResultAsync<TInput, TResult>(input,
                    context => PageRequestFactory.Registered(Context, mapping, options, context), token)
                .ConfigureAwait(false);
        }

        if (target.Factory is not { } factory)
        {
            return NotOpened(Context.Reject(NavigationResult.UnknownPage));
        }

        return await Context.Navigator.OpenLocalResultAsync<TInput, TResult>(input,
            context => new ShellPageRequest(_ => ValueTask.FromResult(factory(_region, context)))
            {
                Options = options,
                Destination = target.Identity
            }, token).ConfigureAwait(false);

        static (NavigationResult, Task<ShellPageResult<TResult>>) NotOpened(NavigationResult reason) =>
            (reason, Task.FromResult<ShellPageResult<TResult>>(new ShellPageResult<TResult>.NotOpened(reason)));
    }
}

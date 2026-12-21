namespace AppShell.Avalonia.Navigation.DeepLinks;

using global::AppShell.Avalonia.Navigation.Regions;
using System.Diagnostics.CodeAnalysis;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.DeepLinks.Routing;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Registration;
using global::AppShell.Avalonia.Navigation.Session;
using global::AppShell.Avalonia.Overlays.Modals;
using global::AppShell.Avalonia.Overlays.Popups;
using global::AppShell.Avalonia.Overlays.Registration;

/// <summary>Maps URI destinations for one window. Registration and resolution never open views.</summary>
public sealed class ShellDeepLinks
{
    private const string DifferentWindows = "Navigation and the form host must belong to the same shell session.";
    private const int MaxRedirects = 8;
    private const string SingleParameter = "A scalar binding needs exactly one path parameter.";
    private const string MissingNavigation = "Provide INavigator to open generated targets.";
    private const string MissingSession = "Provide the window session to open forms.";
    private readonly INavigator? _navigation;
    private readonly NavigationContext? _session;
    private readonly Lock _gate = new();
    private readonly LinkTable _table;
    private volatile Func<DeepLinkMatch, CancellationToken, ValueTask<DeepLinkDecision>>? _intercept;
    private Dictionary<object, ModalPresentation> _presentations = new();
    private Dictionary<object, PopupAnchorId> _anchors = new();

    public ShellDeepLinks()
    {
        _table = new LinkTable(_gate);
    }

    public ShellDeepLinks(INavigator navigation) : this()
    {
        _navigation = navigation ?? throw new ArgumentNullException(nameof(navigation));
        _session = (navigation as NavigationRegion)?.Session;
    }

    public ShellDeepLinks(INavigator navigation, AppShellSession session) : this(navigation)
    {
        ArgumentNullException.ThrowIfNull(session);
        if (_session is not null && !ReferenceEquals(_session, session.Context))
        {
            throw new ArgumentException(DifferentWindows, nameof(session));
        }

        _session = session.Context;
    }

    internal NavigationContext? Session => _session;

    // The router may already have local routes when the region acquires its window.
    internal void ExtendBeforeAttachment(NavigationContext owner)
    {
        lock (_gate)
        {
            var intercept = _intercept;
            var presentations = new Dictionary<object, ModalPresentation>(_presentations);
            var anchors = new Dictionary<object, PopupAnchorId>(_anchors);
            try
            {
                _table.RegisterBatch(() => AppShellServiceCollectionExtensions.ConfigureLinks(owner, this));
            }
            catch when (!_table.IsClosed)
            {
                _intercept = intercept;
                _presentations = presentations;
                _anchors = anchors;
                throw;
            }
        }
    }

    internal void Close()
    {
        lock (_gate)
        {
            _table.Close();
            _intercept = null;
            _presentations.Clear();
            _anchors.Clear();
        }
    }

    internal ShellDeepLinks RegisterRegion<TInput>(string pattern, ShellPageTarget<TInput> target,
        Func<TInput, CancellationToken, Task<NavigationResult>> open) where TInput : IParsable<TInput>
    {
        _table.Add(SingleParameterLink.Create(pattern, target, open));
        return this;
    }

    internal INavigator Navigation =>
        _navigation ?? throw new InvalidOperationException(MissingNavigation);

    public DeepLinkOptions Options
    {
        get => _table.Options;
        set => _table.Options = value;
    }

    public Func<DeepLinkMatch, CancellationToken, ValueTask<DeepLinkDecision>>? Intercept
    {
        get => _intercept;
        set
        {
            lock (_gate)
            {
                ObjectDisposedException.ThrowIf(_table.IsClosed, this);
                _intercept = value;
            }
        }
    }

    public ShellDeepLinks MapPage<TInput>(string pattern, ShellPageTarget<TInput> target, PageOptions? options = null)
        where TInput : IParsable<TInput>
    {
        ArgumentNullException.ThrowIfNull(target);
        var navigation = Navigation;
        _table.Add(SingleParameterLink.Create<TInput>(pattern, target,
            (input, token) => navigation.PushAsync(target, input, options, token)));
        return this;
    }

    public ShellDeepLinks MapPage<TInput, TResult>(string pattern, ShellPageTarget<TInput, TResult> target,
        PageOptions? options = null) where TInput : IParsable<TInput>
    {
        ArgumentNullException.ThrowIfNull(target);
        var navigation = Navigation;
        Func<DeepLinkMatch, CancellationToken, Task<DeepLinkResult<TResult>>> result = (match, token) =>
            LinkDispatch.Page(navigation.PushForResultAsync(target, (TInput)match.Input!, options, token));
        _table.Add(SingleParameterLink.Create<TInput>(pattern, target,
            (input, token) => navigation.PushAsync(target, input, options, token), result));
        return this;
    }

    public ShellDeepLinks MapScalar<TInput>(string pattern,
        Func<TInput, CancellationToken, Task<NavigationResult>> open)
        where TInput : IParsable<TInput>
    {
        _table.Add(SingleParameterLink.Create(pattern, open, open));
        return this;
    }

    public ShellDeepLinks MapRoute<TInput>(string pattern, Func<TInput, CancellationToken, Task<NavigationResult>> open)
        where TInput : IParsable<TInput> => MapRoute(pattern, Scalar<TInput>(pattern), open);

    private static DeepLinkBinding<T> Scalar<T>(string pattern) where T : IParsable<T>
    {
        var parameters = LinkTable.Parse(pattern).Segments.Where(static part => part.Parameter).ToArray();
        if (parameters.Length != 1)
        {
            throw new ArgumentException(SingleParameter, nameof(pattern));
        }

        var key = parameters[0].Value;
        return new DeepLinkBinding<T>(values => values.Get<T>(key), (values, input) => values.Set(key, input));
    }

    public ShellDeepLinks MapRoute(string pattern, Func<DeepLinkValues, CancellationToken, Task<NavigationResult>> open)
    {
        ArgumentNullException.ThrowIfNull(open);
        _table.Add(new LinkRoute(LinkTable.Parse(pattern), null, open, null, null,
            (match, token) => open(match.Values, token), null));
        return this;
    }

    public ShellDeepLinks MapRoute<T>(string pattern, DeepLinkBinding<T> binding,
        Func<T, CancellationToken, Task<NavigationResult>> open)
    {
        ArgumentNullException.ThrowIfNull(open);
        return Register(pattern, open, binding, (match, token) => open((T)match.Input!, token), null, null);
    }

    internal ShellDeepLinks Register<T>(string pattern, object target, DeepLinkBinding<T> binding,
        Func<DeepLinkMatch, CancellationToken, Task<NavigationResult>> open, Delegate? result, string? name)
    {
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(binding);
        ArgumentNullException.ThrowIfNull(open);
        _table.Add(new LinkRoute(LinkTable.Parse(pattern), name, target, values => binding.Read(values),
            binding.Write is { } write ? (values, input) => write(values, (T)input) : null,
            open, result));
        return this;
    }

    public bool Remove(string pattern) => _table.Remove(pattern);

    /// <summary>Match a registered route and parse its input. Does not run Intercept or grant access.
    /// Use OpenDetailedAsync to check the actual outcome of opening a link.</summary>
    public bool Matches(Uri link) => TryResolve(link, out _);

    public bool TryResolve(Uri link, [NotNullWhen(true)] out DeepLinkMatch? match)
    {
        match = _table.Resolve(link).Match;
        return match is not null;
    }

    public Uri CreateUri<TViewModel>(string? name = null) where TViewModel : class =>
        _table.Create(typeof(TViewModel), null, name);

    public Uri CreateUri<T>(ShellPageTarget<T> target, T input, string? name = null) =>
        _table.Create(target, input, name);

    public Uri CreateUri<T, TResult>(ShellPageTarget<T, TResult> target, T input, string? name = null) =>
        _table.Create(target, input, name);

    public Uri CreateUri<T, TResult>(ShellOverlayTarget<T, TResult> target, T input, string? name = null) =>
        _table.Create(target, input, name);

    /// <summary>Overrides the window's default presentation for links to this form.</summary>
    public ShellDeepLinks Present<T, TResult>(ShellOverlayTarget<T, TResult> target, ModalPresentation presentation)
    {
        ArgumentNullException.ThrowIfNull(presentation);
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_table.IsClosed, this);
            _anchors.Remove(target);
            _presentations[target] = presentation;
        }

        return this;
    }

    /// <summary>Opens links to this form at the given anchor. The anchor must be available when opening.</summary>
    public ShellDeepLinks Present<T, TResult>(ShellOverlayTarget<T, TResult> target, PopupAnchorId anchor)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(anchor.Value, nameof(anchor));
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_table.IsClosed, this);
            _presentations.Remove(target);
            _anchors[target] = anchor;
        }

        return this;
    }

    internal async Task<DeepLinkResult<TResult>> ShowAsync<T, TResult>(ShellOverlayTarget<T, TResult> target,
        T input, CancellationToken token)
    {
        var session = _session ?? throw new InvalidOperationException(MissingSession);
        PopupAnchorId anchor;
        bool hasAnchor;
        ModalPresentation? presentation;
        lock (_gate)
        {
            hasAnchor = _anchors.TryGetValue(target, out anchor);
            presentation = _presentations.GetValueOrDefault(target);
        }

        presentation ??= session.Overlays.DefaultPresentation;
        var presented = false;
        var result = await RegisteredOverlay.ShowAsync(session.Overlays, target, factory => hasAnchor
                ? session.Navigation.Popups.ShowAsync(anchor, input, factory, token)
                : session.Navigation.Modals.ShowAsync(input, factory, presentation, token), () => presented = true)
            .ConfigureAwait(false);
        return LinkDispatch.Form(result, presented, token);
    }

    /// <summary>Opens a page or form from a link. Waits for the page to open or the form to close.</summary>
    public Task<NavigationResult> OpenAsync(Uri link, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(link);
        if (cancellationToken.IsCancellationRequested)
        {
            return Task.FromCanceled<NavigationResult>(cancellationToken);
        }

        if (Intercept is not null)
        {
            return OpenRouteAsync(link, cancellationToken);
        }

        if (_table.OpenSimple(link, cancellationToken) is { } simple)
        {
            return simple;
        }

        var (_, route, match) = _table.Resolve(link);
        return route is null
            ? Task.FromResult(NavigationResult.UnknownPage)
            : route.Open(match!, cancellationToken);
    }

    private async Task<NavigationResult> OpenRouteAsync(Uri link, CancellationToken token) =>
        (await OpenDetailedAsync(link, token).ConfigureAwait(false)).Navigation;

    /// <summary>Opens a link and reports the opening outcome. For forms, waits until the form closes.</summary>
    public async Task<DeepLinkResult> OpenDetailedAsync(Uri link, CancellationToken cancellationToken = default)
    {
        var (status, route, match) = await PrepareAsync(link, cancellationToken);
        if (route is null)
        {
            return status;
        }

        return LinkDispatch.From(await route.Open(match!, cancellationToken).ConfigureAwait(false));
    }

    /// <summary>Opens a link and waits for the page or form to return its result.</summary>
    /// <remarks>Cancellation before presenting a form cancels the task. After presentation, the form result
    /// reports its dismissal reason and the opening remains successful.</remarks>
    public async Task<DeepLinkResult<TResult>> OpenForResultAsync<TResult>(Uri link,
        CancellationToken cancellationToken = default)
    {
        var (status, route, match) = await PrepareAsync(link, cancellationToken);
        if (route is null)
        {
            return new DeepLinkResult<TResult>(status);
        }

        if (route.OpenForResult is not Func<DeepLinkMatch, CancellationToken, Task<DeepLinkResult<TResult>>> open)
        {
            return new DeepLinkResult<TResult>(new DeepLinkResult(DeepLinkStatus.ResultTypeMismatch,
                NavigationResult.Rejected));
        }

        return await open(match!, cancellationToken).ConfigureAwait(false);
    }

    private async ValueTask<(DeepLinkResult Status, LinkRoute? Route, DeepLinkMatch? Match)> PrepareAsync(
        Uri link, CancellationToken token)
    {
        for (var redirects = 0; redirects <= MaxRedirects; redirects++)
        {
            token.ThrowIfCancellationRequested();
            var (status, route, match) = _table.Resolve(link);
            if (route is null || match is null)
            {
                return (new DeepLinkResult(status, NavigationResult.UnknownPage), null, null);
            }

            if (Intercept is { } intercept)
            {
                var decision = await intercept(match, token);
                token.ThrowIfCancellationRequested();
                if (decision is { Destination: { } next })
                {
                    link = next;
                    continue;
                }

                if (decision != DeepLinkDecision.Allow)
                {
                    return (LinkDispatch.From(NavigationResult.Rejected), null, null);
                }
            }

            return (LinkDispatch.From(NavigationResult.Completed), route, match);
        }

        return (new DeepLinkResult(DeepLinkStatus.RedirectLoop, NavigationResult.Rejected), null, null);
    }
}

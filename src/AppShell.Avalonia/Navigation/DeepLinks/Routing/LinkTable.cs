namespace AppShell.Avalonia.Navigation.DeepLinks.Routing;

using global::AppShell.Avalonia.Navigation.Contracts;

internal sealed class LinkTable
{
    private const string InvalidPattern = "Invalid deep link pattern: {0}";
    private const string Conflict = "The deep link pattern or name conflicts with an existing route: {0}";
    private const string NoWriter = "No matching reversible deep link is registered for this target.";
    private const string Shadowed = "The generated URI resolves to a different route.";
    private const string InvalidOptions = "Invalid deep link limits or duplicate policy.";
    private readonly Lock _gate;
    private readonly Dictionary<Uri, LinkRoute> _simple = [];
    private volatile LinkRoute[] _routes = [];
    private static readonly DeepLinkOptions _defaults = new();
    private volatile DeepLinkOptions _options = _defaults;

    internal LinkTable(Lock gate)
    {
        _gate = gate;
    }

    internal bool IsClosed { get; private set; }

    internal void Close()
    {
        lock (_gate)
        {
            IsClosed = true;
            _routes = [];
            _simple.Clear();
        }
    }

    internal DeepLinkOptions Options
    {
        get => _options;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            if (value.MaxUriLength <= 0 || value.MaxParameters < 0 || !Enum.IsDefined(value.Duplicates))
            {
                throw new ArgumentException(InvalidOptions, nameof(value));
            }

            lock (_gate)
            {
                ObjectDisposedException.ThrowIf(IsClosed, typeof(ShellDeepLinks));
                if (value.IgnoreCase != _options.IgnoreCase ||
                    value.IgnoreTrailingSlash != _options.IgnoreTrailingSlash)
                {
                    for (var i = 0; i < _routes.Length; i++)
                    {
                        Validate(_routes[i], _routes.Take(i), value);
                    }
                }

                _options = value;
            }
        }
    }

    internal static LinkPattern Parse(string pattern) => LinkPattern.Parse(pattern)
                                                         ?? throw new ArgumentException(
                                                             string.Format(InvalidPattern, pattern), nameof(pattern));

    internal void RegisterBatch(Action register)
    {
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(IsClosed, typeof(ShellDeepLinks));
            var routes = _routes;
            var options = _options;
            try
            {
                register();
            }
            catch when (!IsClosed)
            {
                _routes = routes;
                _options = options;
                _simple.Clear();
                foreach (var route in routes)
                {
                    if (route.Prefix is { } prefix)
                    {
                        _simple.Add(prefix, route);
                    }
                }

                throw;
            }
        }
    }

    internal void Add(LinkRoute route)
    {
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(IsClosed, typeof(ShellDeepLinks));
            Validate(route, _routes, Options);
            if (route.Prefix is { } prefix && !_simple.TryAdd(prefix, route))
            {
                throw new ArgumentException(string.Format(Conflict, route.Pattern.Text));
            }

            _routes = _routes.Append(route).OrderBy(static route => route.Pattern,
                Comparer<LinkPattern>.Create(static (left, right) => left.Compare(right))).ToArray();
        }
    }

    private static void Validate(LinkRoute route, IEnumerable<LinkRoute> previous, DeepLinkOptions options)
    {
        if (options.IgnoreTrailingSlash && route.Pattern.Text.EndsWith('/') && route.Pattern.Segments.Length != 0 ||
            previous.Any(other => route.Pattern.Conflicts(other.Pattern, options.IgnoreCase) ||
                                  route.Name is not null && route.Name == other.Name &&
                                  ReferenceEquals(route.Target, other.Target)))
        {
            throw new ArgumentException(string.Format(Conflict, route.Pattern.Text));
        }
    }

    internal bool Remove(string pattern)
    {
        lock (_gate)
        {
            var next = _routes.Where(route => route.Pattern.Text != pattern).ToArray();
            if (next.Length == _routes.Length)
            {
                return false;
            }

            if (_routes.First(route => route.Pattern.Text == pattern).Prefix is { } prefix)
            {
                _simple.Remove(prefix);
            }

            _routes = next;
            return true;
        }
    }

    internal Task<NavigationResult>? OpenSimple(Uri link, CancellationToken cancellationToken)
    {
        LinkRoute? route;
        lock (_gate)
        {
            if (_simple.Count != _routes.Length || Options != _defaults)
            {
                return null;
            }

            if (link.OriginalString.Length > _options.MaxUriLength || !SingleParameterLink.IsSupported(link) ||
                !_simple.TryGetValue(new Uri(link, "."), out route))
            {
                return Task.FromResult(NavigationResult.UnknownPage);
            }
        }

        return SingleParameterLink.ReadSegment(link) is { } segment
            ? route.Direct!(segment, cancellationToken)
            : Task.FromResult(NavigationResult.UnknownPage);
    }

    internal Uri Create(object target, object? input, string? name)
    {
        var route = _routes.FirstOrDefault(candidate => ReferenceEquals(candidate.Target, target) &&
                                                        (name is null || candidate.Name == name));
        if (route?.Write is null)
        {
            throw new InvalidOperationException(NoWriter);
        }

        var values = new DeepLinkValues(Options);
        route.Write(values, input!);
        var uri = route.Prefix is { } prefix
            ? SingleParameterLink.CreateUri(prefix, values.Get(route.Pattern.Segments[^1].Value))
            : LinkWriter.Create(route.Pattern, values, Options);
        var resolution = Resolve(uri);
        if (!ReferenceEquals(resolution.Route, route))
        {
            throw new ArgumentException(Shadowed, nameof(input));
        }

        return uri;
    }

    internal (DeepLinkStatus Status, LinkRoute? Route, DeepLinkMatch? Match) Resolve(Uri uri)
    {
        ArgumentNullException.ThrowIfNull(uri);
        var options = Options;
        var address = LinkAddress.Parse(uri, options);
        var failure = address is null ? DeepLinkStatus.InvalidParameters : DeepLinkStatus.NotFound;
        Uri? prefix = null;
        foreach (var route in _routes)
        {
            DeepLinkValues? values;
            if (route.Prefix is not null && !SingleParameterLink.IsSupported(uri))
            {
                continue;
            }

            // Legacy scalar links can round-trip escaped values and empty literal segments.
            // Use the common path matcher whenever the address supports it.
            if (route.Prefix is not null && address is null)
            {
                if (options.MaxParameters < 1 || uri.OriginalString.Length > options.MaxUriLength)
                {
                    continue;
                }

                prefix ??= new Uri(uri, ".");
                if (prefix != route.Prefix || SingleParameterLink.ReadSegment(uri) is not { } segment)
                {
                    continue;
                }

                values = new DeepLinkValues(options);
                values.Add(route.Pattern.Segments[^1].Value, segment);
            }
            else
            {
                if (address is null || !address.Matches(route.Pattern, options))
                {
                    continue;
                }

                failure = DeepLinkStatus.InvalidParameters;
                values = address.Bind(route.Pattern, options);
                if (values is null)
                {
                    continue;
                }
            }

            failure = DeepLinkStatus.InvalidParameters;
            object? input;
            try
            {
                input = route.Read is null ? values : route.Read(values);
            }
            catch (Exception error) when (error is ArgumentException or FormatException or OverflowException)
            {
                return (failure, null, null);
            }

            if (!values.IsValid ||
                (route.Read is null
                    ? values.HasDuplicates && options.Duplicates == DeepLinkDuplicates.Reject
                    : !values.AllRead))
            {
                return (failure, null, null);
            }

            return (DeepLinkStatus.Opened, route,
                new DeepLinkMatch(uri, route.Pattern.Text, route.Target, input, values));
        }

        return (failure, null, null);
    }
}

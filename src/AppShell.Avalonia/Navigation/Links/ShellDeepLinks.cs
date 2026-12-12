namespace AppShell.Avalonia.Navigation.Links;

using System.Globalization;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Registration;

/// <summary>Maps absolute URIs with one final path parameter to typed destinations in one window.</summary>
public sealed class ShellDeepLinks
{
    private const string InvalidPattern = "Use an absolute URI ending in a single /{parameter} segment.";
    private const string DuplicatePattern = "A route with the same origin and path is already registered.";
    private const string MissingNavigation = "Provide IAppShellViewModelNavigation to open generated targets.";
    private readonly IAppShellViewModelNavigation? _navigation;
    private readonly Dictionary<Uri, Func<string, CancellationToken, Task<NavigationResult>>> _routes = [];

    public ShellDeepLinks()
    {
    }

    public ShellDeepLinks(IAppShellViewModelNavigation navigation)
    {
        ArgumentNullException.ThrowIfNull(navigation);
        _navigation = navigation;
    }

    public ShellDeepLinks Map<TInput>(string pattern, ShellPageTarget<TInput> target, ShellPageOptions? options = null)
        where TInput : IParsable<TInput>
    {
        ArgumentNullException.ThrowIfNull(target);
        var navigation = _navigation ?? throw new InvalidOperationException(MissingNavigation);
        return Map<TInput>(pattern, (input, token) => navigation.PushAsync(target, input, options, token));
    }

    public ShellDeepLinks Map<TInput, TResult>(string pattern, ShellPageTarget<TInput, TResult> target,
        ShellPageOptions? options = null) where TInput : IParsable<TInput>
    {
        ArgumentNullException.ThrowIfNull(target);
        var navigation = _navigation ?? throw new InvalidOperationException(MissingNavigation);
        return Map<TInput>(pattern, (input, token) => navigation.PushAsync(target, input, options, token));
    }

    /// <summary>Registers a typed handler, including navigation without a service container.</summary>
    public ShellDeepLinks Map<TInput>(string pattern, Func<TInput, CancellationToken, Task<NavigationResult>> open)
        where TInput : IParsable<TInput>
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(pattern);
        ArgumentNullException.ThrowIfNull(open);
        var start = pattern.LastIndexOf('/') + 1;
        if (start == 0 || pattern.Length - start < 3 || pattern[start] != '{' || pattern[^1] != '}' ||
            pattern.IndexOf('{') != start || pattern.IndexOf('}') != pattern.Length - 1 ||
            pattern.LastIndexOf('{') != start ||
            !Uri.TryCreate(pattern[..start], UriKind.Absolute, out var prefix) || !IsSupported(prefix))
        {
            throw new ArgumentException(InvalidPattern, nameof(pattern));
        }

        if (!_routes.TryAdd(prefix, (segment, token) =>
                TInput.TryParse(segment, CultureInfo.InvariantCulture, out var value)
                    ? open(value, token)
                    : Task.FromResult(NavigationResult.UnknownPage)))
        {
            throw new ArgumentException(DuplicatePattern, nameof(pattern));
        }

        return this;
    }

    public Task<NavigationResult> OpenAsync(Uri link, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(link);
        if (cancellationToken.IsCancellationRequested)
        {
            return Task.FromCanceled<NavigationResult>(cancellationToken);
        }

        if (!IsSupported(link) || !_routes.TryGetValue(new Uri(link, "."), out var open))
        {
            return Task.FromResult(NavigationResult.UnknownPage);
        }

        var path = link.AbsolutePath;
        var segment = Uri.UnescapeDataString(path[(path.LastIndexOf('/') + 1)..]);
        if (string.IsNullOrWhiteSpace(segment) || segment.Contains('/') || segment.Contains('\\') ||
            segment.Any(char.IsControl))
        {
            return Task.FromResult(NavigationResult.UnknownPage);
        }

        return open(segment, cancellationToken);
    }

    private static bool IsSupported(Uri uri) =>
        uri.IsAbsoluteUri && uri.IsWellFormedOriginalString() && !uri.IsFile &&
        uri.Host.Length > 0 && uri.UserInfo.Length == 0 &&
        uri.Fragment.Length == 0 && uri.Query.Length == 0;
}

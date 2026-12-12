namespace AppShell.Avalonia.Navigation.DeepLinks.Routing;

using global::AppShell.Avalonia.Navigation.Contracts;

internal sealed record LinkRoute(
    LinkPattern Pattern,
    string? Name,
    object Target,
    Func<DeepLinkValues, object?>? Read,
    Action<DeepLinkValues, object>? Write,
    Func<DeepLinkMatch, CancellationToken, Task<NavigationResult>> Open,
    Delegate? OpenForResult,
    Uri? Prefix = null,
    Func<string, CancellationToken, Task<NavigationResult>>? Direct = null);

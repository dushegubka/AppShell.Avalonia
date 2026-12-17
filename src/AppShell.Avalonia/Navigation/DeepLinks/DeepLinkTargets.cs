namespace AppShell.Avalonia.Navigation.DeepLinks;

using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.DeepLinks.Routing;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Registration;
using global::AppShell.Avalonia.Overlays.Registration;

public static class DeepLinkTargets
{
    public static ShellDeepLinks MapPage<T>(this ShellDeepLinks links, string pattern, ShellPageTarget<T> target,
        DeepLinkBinding<T> binding, Func<T, PageOptions?>? options = null, string? name = null)
    {
        var navigation = links.Navigation;
        return links.Register(pattern, target, binding,
            (match, token) => navigation.PushAsync(target, (T)match.Input!,
                ForLink(match, options?.Invoke((T)match.Input!)), token), null, name);
    }

    public static ShellDeepLinks MapPage<T, TResult>(this ShellDeepLinks links, string pattern,
        ShellPageTarget<T, TResult> target, DeepLinkBinding<T> binding,
        Func<T, PageOptions?>? options = null, string? name = null)
    {
        var navigation = links.Navigation;
        Func<DeepLinkMatch, CancellationToken, Task<DeepLinkResult<TResult>>> result = (match, token) =>
            LinkDispatch.Page(navigation.PushForResultAsync(target, (T)match.Input!,
                ForLink(match, options?.Invoke((T)match.Input!)), token));
        return links.Register(pattern, target, binding,
            (match, token) => navigation.PushAsync(target, (T)match.Input!,
                ForLink(match, options?.Invoke((T)match.Input!)), token), result, name);
    }

    public static ShellDeepLinks MapViewModel<T>(this ShellDeepLinks links, string pattern,
        PageOptions? options = null, string? name = null) where T : class
    {
        var navigation = links.Navigation;
        return links.Register(pattern, typeof(T), new DeepLinkBinding<object?>(static _ => null, static (_, _) => { }),
            (match, token) => options is null
                ? navigation.PushViewModelAsync<T>(cancellationToken: token)
                : navigation.PushViewModelAsync<T>(ForLink(match, options)!, token), null, name);
    }

    private static PageOptions? ForLink(DeepLinkMatch match, PageOptions? options)
    {
        if (options is not { DuplicatePolicy: not ShellPageDuplicatePolicy.Allow } ||
            options.Key is not null && options.Reuse == ShellPageReuse.AlwaysPush)
        {
            return options;
        }

        // Two parses can create distinct arrays or reference-type inputs for the exact same URI.
        return new PageOptions
        {
            LinkRequestKey = new ShellPageKey((match.Pattern, match.Uri.OriginalString)),
            Key = options.Key,
            DuplicatePolicy = options.DuplicatePolicy,
            Section = options.Section,
            Group = options.Group,
            ActivateRegion = options.ActivateRegion,
            ReturnToPreviousSectionOnBack = options.ReturnToPreviousSectionOnBack,
            Reuse = options.Reuse,
            Transitions = options.Transitions
        };
    }

    public static ShellDeepLinks MapForm<T, TResult>(this ShellDeepLinks links, string pattern,
        ShellOverlayTarget<T, TResult> target, DeepLinkBinding<T> binding, string? name = null)
    {
        Func<DeepLinkMatch, CancellationToken, Task<DeepLinkResult<TResult>>> result = (match, token) =>
            links.ShowAsync(target, (T)match.Input!, token);
        return links.Register(pattern, target, binding,
            async (match, token) =>
                (await links.ShowAsync(target, (T)match.Input!, token).ConfigureAwait(false)).Opening.Navigation,
            result, name);
    }
}

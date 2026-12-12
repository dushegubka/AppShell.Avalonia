namespace AppShell.Avalonia.Navigation.DeepLinks;

using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.DeepLinks.Routing;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Registration;
using global::AppShell.Avalonia.Overlays.Registration;

public static class DeepLinkTargets
{
    public static ShellDeepLinks MapPage<T>(this ShellDeepLinks links, string pattern, ShellPageTarget<T> target,
        DeepLinkBinding<T> binding, Func<T, ShellPageOptions?>? options = null, string? name = null)
    {
        var navigation = links.Navigation;
        return links.Register(pattern, target, binding,
            (input, token) => navigation.PushAsync(target, input, options?.Invoke(input), token), null, name);
    }

    public static ShellDeepLinks MapPage<T, TResult>(this ShellDeepLinks links, string pattern,
        ShellPageTarget<T, TResult> target, DeepLinkBinding<T> binding,
        Func<T, ShellPageOptions?>? options = null, string? name = null)
    {
        var navigation = links.Navigation;
        Func<object, CancellationToken, Task<DeepLinkResult<TResult>>> result = (input, token) =>
            LinkDispatch.Page(navigation.PushForResultAsync(target, (T)input, options?.Invoke((T)input), token));
        return links.Register(pattern, target, binding,
            (input, token) => navigation.PushAsync(target, input, options?.Invoke(input), token), result, name);
    }

    public static ShellDeepLinks MapViewModel<T>(this ShellDeepLinks links, string pattern,
        ShellPageOptions? options = null, string? name = null) where T : class
    {
        var navigation = links.Navigation;
        return links.Register(pattern, typeof(T), new DeepLinkBinding<object?>(static _ => null, static (_, _) => { }),
            (_, token) => options is null
                ? navigation.PushViewModelAsync<T>(token)
                : navigation.PushViewModelAsync<T>(options, token), null, name);
    }

    public static ShellDeepLinks MapForm<T, TResult>(this ShellDeepLinks links, string pattern,
        ShellOverlayTarget<T, TResult> target, DeepLinkBinding<T> binding, string? name = null)
    {
        Func<object, CancellationToken, Task<DeepLinkResult<TResult>>> result = (input, token) =>
            links.ShowAsync(target, (T)input, token);
        return links.Register(pattern, target, binding,
            async (input, token) =>
                (await links.ShowAsync(target, input, token).ConfigureAwait(false)).Opening.Navigation,
            result, name);
    }
}

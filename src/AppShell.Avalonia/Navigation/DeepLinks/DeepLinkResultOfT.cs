namespace AppShell.Avalonia.Navigation.DeepLinks;

using global::AppShell.Avalonia.Navigation.Results;
using global::AppShell.Avalonia.Overlays.Results;

public sealed record DeepLinkResult<TResult>(
    DeepLinkResult Opening,
    ShellPageResult<TResult>? Page = null,
    OverlayResult<TResult>? Form = null);

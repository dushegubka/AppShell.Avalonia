namespace AppShell.Avalonia.Navigation.DeepLinks.Routing;

using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Results;
using global::AppShell.Avalonia.Overlays.Results;

internal static class LinkDispatch
{
    internal static DeepLinkResult From(NavigationResult status) => new(status switch
    {
        NavigationResult.Completed => DeepLinkStatus.Opened,
        NavigationResult.Ignored => DeepLinkStatus.Ignored,
        NavigationResult.Rejected or NavigationResult.QueueFull => DeepLinkStatus.Rejected,
        NavigationResult.HostUnavailable => DeepLinkStatus.Unavailable,
        _ => DeepLinkStatus.NotFound
    }, status);

    internal static async Task<DeepLinkResult<T>> Page<T>(Task<ShellPageResult<T>> pending)
    {
        var result = await pending.ConfigureAwait(false);
        var navigation = result is ShellPageResult<T>.NotOpened rejected ? rejected.Reason : NavigationResult.Completed;
        return new DeepLinkResult<T>(From(navigation), Page: result);
    }

    internal static async Task<DeepLinkResult<T>> Form<T>(Task<OverlayResult<T>> pending)
    {
        var result = await pending.ConfigureAwait(false);
        var navigation = result switch
        {
            OverlayResult<T>.Closed { Reason: OverlayDismissal.HostClosed or OverlayDismissal.AnchorUnavailable }
                => NavigationResult.HostUnavailable,
            OverlayResult<T>.Closed
                {
                    Reason: OverlayDismissal.UnsupportedPresentation or OverlayDismissal.OwnerInactive
                }
                => NavigationResult.Rejected,
            _ => NavigationResult.Completed
        };
        return new DeepLinkResult<T>(From(navigation), Form: result);
    }
}

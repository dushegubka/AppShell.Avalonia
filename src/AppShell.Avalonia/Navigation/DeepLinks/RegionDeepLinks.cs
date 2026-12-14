namespace AppShell.Avalonia.Navigation.DeepLinks;

using global::Avalonia.Threading;
using Contracts;
using Pages;
using Regions;
using Registration;

/// <summary>Routes a typed URI to one region, optionally opening its owner first.</summary>
public static class RegionDeepLinks
{
    extension(ShellDeepLinks links)
    {
        /// <summary>Open a link in an existing or pending region, replacing the previous detail stack.</summary>
        public ShellDeepLinks MapRegion<TInput>(string pattern, NavigationRegion region, ShellPageTarget<TInput> target)
            where TInput : IParsable<TInput>
        {
            ArgumentNullException.ThrowIfNull(region);
            ArgumentNullException.ThrowIfNull(target);
            return links.RegisterRegion(pattern, target, async (input, token) =>
            {
                if (!await region.WaitForHostAsync(token).ConfigureAwait(false))
                {
                    return NavigationResult.HostUnavailable;
                }

                if (links.Session is { } owner && owner.WindowSession != region.Session.WindowSession)
                {
                    return NavigationResult.Rejected;
                }

                return await region.ReplaceStackAsync(target, input, cancellationToken: token).ConfigureAwait(false);
            });
        }

        /// <summary>The owner request can specify a section and page reuse. A refusal stops the chain.</summary>
        public ShellDeepLinks MapRegion<TInput>(string pattern, NavigationRegion region, ShellPageTarget<TInput> target,
            IAppShellNavigation parent, ShellPageRequest owner) where TInput : IParsable<TInput>
        {
            ArgumentNullException.ThrowIfNull(region);
            ArgumentNullException.ThrowIfNull(target);
            ArgumentNullException.ThrowIfNull(parent);
            ArgumentNullException.ThrowIfNull(owner);
            return links.RegisterRegion(pattern, target, async (input, token) =>
            {
                if (region.Session.Region is { } bound && parent != bound.Parent.Session.Navigation ||
                    links.Session is { } window && parent != window.Navigation)
                {
                    return NavigationResult.Rejected;
                }

                if (!await Dispatcher.UIThread.InvokeAsync(() => region.Session.Region?.IsConnected == true))
                {
                    var status = await parent.PushAsync(owner, token).ConfigureAwait(false);
                    if (status != NavigationResult.Completed)
                    {
                        return status;
                    }
                }

                var node = await Dispatcher.UIThread.InvokeAsync(
                    () => region.Session.Region is { IsConnected: true } visible ? visible : null,
                    DispatcherPriority.Loaded);
                if (node is null)
                {
                    return NavigationResult.HostUnavailable;
                }

                if (parent != node.Parent.Session.Navigation)
                {
                    return NavigationResult.Rejected;
                }

                return await region.ReplaceStackAsync(target, input, cancellationToken: token).ConfigureAwait(false);
            });
        }
    }
}

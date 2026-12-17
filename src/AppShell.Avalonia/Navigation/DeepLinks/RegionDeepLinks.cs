namespace AppShell.Avalonia.Navigation.DeepLinks;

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
                var admission = await region.WaitForHostAsync(token).ConfigureAwait(false);
                if (admission != NavigationResult.Completed)
                {
                    return admission;
                }

                if (links.Session is { } owner && owner.WindowSession != region.Session.WindowSession)
                {
                    return NavigationResult.Rejected;
                }

                return await region.ReplaceStackAsync(target, input, cancellationToken: token).ConfigureAwait(false);
            });
        }

        /// <summary>Open the owner on demand. A new owner and region are created together after removal.</summary>
        /// <remarks>Each factory invocation must return a fresh region and the page that binds to it.
        /// Overlapping opens share the attached owner. The page owns its region after attachment.</remarks>
        public ShellDeepLinks MapRegion<TInput>(string pattern, ShellPageTarget<TInput> target,
            INavigator parent, Func<(NavigationRegion Region, ShellPageRequest Owner)> create)
            where TInput : IParsable<TInput>
        {
            ArgumentNullException.ThrowIfNull(create);
            ArgumentNullException.ThrowIfNull(parent);
            ArgumentNullException.ThrowIfNull(target);
            var route = new RegionRoute(parent, create);
            return links.RegisterRegion(pattern, target,
                (input, token) => route.OpenAsync(links, target, input, token));
        }
    }
}

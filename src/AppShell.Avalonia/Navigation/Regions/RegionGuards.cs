namespace AppShell.Avalonia.Navigation.Regions;

using Guards;
using Session;
using global::Avalonia.Controls;

internal static class RegionGuards
{
    internal static async Task CheckChildrenAsync(RegionCollection owner, Page page, NavigatingFromEventArgs args,
        CancellationToken token)
    {
        var children = owner.Children;
        for (var i = children.Count - 1; i >= 0 && !args.Cancel; i--)
        {
            var child = children[i];
            if (child.Owner != page || child.Host is not { } host)
            {
                continue;
            }

            if (host.IsNavigating || token.IsCancellationRequested)
            {
                args.Cancel = true;
                return;
            }

            var modals = host.ModalStack;
            var pages = host.NavigationStack;
            await CheckPagesAsync(child.Region.Session, modals, args, token);
            await CheckPagesAsync(child.Region.Session, pages, args, token);
            if (token.IsCancellationRequested || host.IsNavigating || child.Host != host ||
                i >= children.Count || children[i] != child ||
                !host.NavigationStack.SequenceEqual(pages) || !host.ModalStack.SequenceEqual(modals))
            {
                args.Cancel = true;
            }
        }
    }

    private static async Task CheckPagesAsync(NavigationContext session, IReadOnlyList<Page> stack,
        NavigatingFromEventArgs args, CancellationToken token)
    {
        for (var index = stack.Count - 1; index >= 0 && !args.Cancel; index--)
        {
            if (token.IsCancellationRequested)
            {
                args.Cancel = true;
                return;
            }

            var page = stack[index];
            if (session.Regions is { } children)
            {
                await CheckChildrenAsync(children, page, args, token);
            }

            if (session.Pages.FindLeaveCallback(page) is { } guard)
            {
                await guard.CheckAsync(args, token);
            }

            if (!args.Cancel && !await PageLeaveGuard.CanLeaveAsync(page, token))
            {
                args.Cancel = true;
            }
        }
    }
}

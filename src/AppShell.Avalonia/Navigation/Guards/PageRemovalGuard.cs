namespace AppShell.Avalonia.Navigation.Guards;

using global::Avalonia.Controls;
using Regions;
using Session;

/// <summary>Check entries skipped by the native top-page Navigating event.</summary>
internal sealed class PageRemovalGuard : IDisposable
{
    private readonly NavigationContext _session;
    private readonly NavigationPage _stack;
    private readonly Page _origin;
    private readonly Page _destination;
    private readonly CancellationToken _token;

    private PageRemovalGuard(NavigationContext session, NavigationPage stack, Page origin, Page destination,
        CancellationToken token)
    {
        _session = session;
        _stack = stack;
        _origin = origin;
        _destination = destination;
        _token = token;
        origin.Navigating += CheckRangeAsync;
    }

    internal static PageRemovalGuard? Observe(NavigationContext session, NavigationPage stack, Page? destination,
        CancellationToken token)
    {
        if (stack.StackDepth <= 1 || stack.CurrentPage is not { } origin ||
            stack.StackDepth == 2 && (session.Regions is null || session.ObservedSection == stack))
        {
            return null;
        }

        return new PageRemovalGuard(session, stack, origin, destination ?? stack.NavigationStack[0], token);
    }

    private async Task CheckRangeAsync(NavigatingFromEventArgs args)
    {
        if (args.Cancel)
        {
            return;
        }

        using var lifetime = CancellationTokenSource.CreateLinkedTokenSource(_token, _session.AttachmentToken);
        var token = lifetime.Token;
        var history = _stack.NavigationStack;
        // The active section has a RegionCollection handler. Inactive sections do not.
        var checkChildren = _session.ObservedSection != _stack;
        if (checkChildren && _session.Regions is { } regions)
        {
            await RegionGuards.CheckChildrenAsync(regions, _origin, args, token);
        }

        for (var index = history.Count - 2; index >= 0 && !args.Cancel; index--)
        {
            var page = history[index];
            if (ReferenceEquals(page, _destination))
            {
                break;
            }

            await CheckPageAsync(_session, page, args, token, checkChildren);
        }

        args.Cancel |= token.IsCancellationRequested || !ReferenceEquals(_origin, _stack.CurrentPage) ||
                       !_stack.NavigationStack.SequenceEqual(history);
    }

    internal static async Task CheckPageAsync(NavigationContext session, Page page, NavigatingFromEventArgs args,
        CancellationToken token, bool checkChildren = true)
    {
        if (token.IsCancellationRequested)
        {
            args.Cancel = true;
            return;
        }

        if (checkChildren && session.Regions is { } regions)
        {
            await RegionGuards.CheckChildrenAsync(regions, page, args, token);
        }

        if (!args.Cancel && session.Pages.FindLeaveCallback(page) is { } guard)
        {
            await guard.CheckAsync(args, token);
        }

        if (!args.Cancel && !await PageLeaveGuard.CanLeaveAsync(page, token))
        {
            args.Cancel = true;
        }
    }

    public void Dispose() => _origin.Navigating -= CheckRangeAsync;
}

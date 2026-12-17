namespace AppShell.Avalonia.Navigation.DeepLinks;

using global::Avalonia.Threading;
using Contracts;
using Pages;
using Regions;
using Registration;

/// <summary>Serializes the owner and detail as one route, without retaining a removed page.</summary>
internal sealed class RegionRoute
{
    private readonly INavigator _parent;
    private readonly Session.NavigationQueue _queue;
    private readonly Func<(NavigationRegion Region, ShellPageRequest Owner)> _create;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private WeakReference<NavigationRegion>? _last;

    internal RegionRoute(INavigator parent, Func<(NavigationRegion Region, ShellPageRequest Owner)> create)
    {
        _parent = parent;
        _queue = (parent as NavigationRegion)?.Session.Queue ?? new Session.NavigationQueue();
        _create = create;
    }

    internal async Task<NavigationResult> OpenAsync<T>(ShellDeepLinks links, ShellPageTarget<T> target,
        T input, CancellationToken token)
    {
        var lifetime = (_parent as NavigationRegion)?.Session.WindowToken ?? links.Session?.WindowToken ?? default;
        var admission = await _queue.EnterAsync(_gate, token, lifetime).ConfigureAwait(false);
        if (admission != NavigationResult.Completed)
        {
            return (_parent as NavigationRegion)?.Session.Reject(admission) ?? admission;
        }

        try
        {
            return await Dispatcher.UIThread.InvokeAsync(async () =>
            {
                token.ThrowIfCancellationRequested();
                if (lifetime.IsCancellationRequested)
                {
                    return NavigationResult.HostUnavailable;
                }

                if (links.Session is { } session && _parent.Root != session.WindowSession.Navigation)
                {
                    return NavigationResult.Rejected;
                }

                if (_last is not null && _last.TryGetTarget(out var active) &&
                    active.Session.Region?.IsConnected == true)
                {
                    return await active.ReplaceStackAsync(target, input, cancellationToken: token);
                }

                var (region, owner) = _create();
                try
                {
                    var status = await OpenOwnerAsync(region, owner, token);
                    if (status != NavigationResult.Completed)
                    {
                        return status;
                    }

                    _last = new WeakReference<NavigationRegion>(region);
                    return await region.ReplaceStackAsync(target, input, cancellationToken: token);
                }
                finally
                {
                    if (region.Session.Region is null)
                    {
                        await region.DisposeAsync();
                    }
                }
            });
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task<NavigationResult> OpenOwnerAsync(NavigationRegion region, ShellPageRequest owner,
        CancellationToken token)
    {
        if (region.Session.IsDisposed || region.Session.Region is { } bound && _parent != bound.Parent)
        {
            return NavigationResult.Rejected;
        }

        if (region.Session.Region?.IsConnected != true)
        {
            var status = await _parent.PushAsync(owner, token);
            if (status != NavigationResult.Completed)
            {
                return status;
            }
        }

        var node = await Dispatcher.UIThread.InvokeAsync(() => region.Session.Region, DispatcherPriority.Loaded);
        if (node?.IsConnected != true)
        {
            return NavigationResult.HostUnavailable;
        }

        return _parent == node.Parent ? NavigationResult.Completed : NavigationResult.Rejected;
    }
}

namespace AppShell.Avalonia.Navigation.Regions;

using Contracts;
using Events.Delivery;
using Session;
using global::Avalonia.Controls;
using global::Avalonia.Threading;

/// <summary>Allocated on first use. A page, rather than a view attachment, owns its child regions.</summary>
internal sealed class RegionCollection
{
    private const string AlreadyBound = "A navigation region can only belong to one page and one window.";
    private readonly NavigationContext _session;
    private readonly List<RegionNode> _children = [];
    private RegionNode? _active;
    private Page? _observed;
    internal bool ForwardingBack { get; private set; }
    internal CancellationToken NavigationToken { get; set; }
    internal IReadOnlyList<RegionNode> Children => _children;

    internal RegionCollection(NavigationContext session)
    {
        _session = session;
        Context = session.Navigation;
        session.Pages.Releasing += OnPageRemoved;
    }

    internal NavigationRegion Context { get; }
    internal bool CanGoBack => _active is { IsVisible: true } child && child.Region.CanGoBack;

    internal void Connect(NavigationRegion region, NavigationPage host, Page owner)
    {
        ObjectDisposedException.ThrowIf(region.Session.IsDisposed, region);
        if (region.IsWindow || region == Context || region.Session.Region is { } existing &&
            (existing.Parent != Context || existing.Owner != owner))
        {
            throw new InvalidOperationException(AlreadyBound);
        }

        if (region.Session.Region is not { } node)
        {
            node = new RegionNode(this, region, owner);
            _children.Add(node);
            _session.Pages.ObserveLifecycle(_session.CurrentStack!, owner);
            region.Session.Region = node;
        }

        node.Connect(host, _session.AttachedShell!);
        node.ObserveEvents(_session.EventSource);
        if (owner == _observed && (_active is null || node.LastActive))
        {
            _active = node;
        }

        _session.Publish();
    }

    internal bool HasNativeTransition => _children.Any(static child =>
        child.Host is { IsNavigating: true } or { ModalStack.Count: > 0 } ||
        child.Region.Session.Regions?.HasNativeTransition == true);

    internal void TransferTo(NavigationContext replacement)
    {
        if (_children.Count == 0)
        {
            return;
        }

        var next = replacement.GetRegions();
        foreach (var child in _children.ToArray())
        {
            var section = _session.Pages.GetEntry(child.Owner)!.Section;
            _children.Remove(child);
            next._children.Add(child);
            replacement.Pages.ObserveLifecycle(section, child.Owner);
            child.Reparent(next, replacement.EventSource);
        }

        _active = null;
        next.ChangeWindow(_session);
    }

    internal void ChangeWindow(NavigationContext previous)
    {
        foreach (var child in _children.ToArray())
        {
            child.Region.Session.ChangeWindow(previous);
        }
    }

    internal void RefreshEvents(NavigationEventSource source)
    {
        foreach (var child in _children)
        {
            child.ObserveEvents(source);
        }
    }

    internal void Observe(Page? current)
    {
        if (_observed == current)
        {
            return;
        }

        if (_observed is not null)
        {
            _observed.Navigating -= CheckRemovalAsync;
        }

        _observed = current;
        _active = null;
        foreach (var child in _children)
        {
            if (child.Owner == current && (_active is null || child.LastActive))
            {
                _active = child;
            }
        }

        if (current is not null)
        {
            current.Navigating += CheckRemovalAsync;
            if (_session.Pages.FindGuard(current) is { } callback)
            {
                current.Navigating -= callback;
                current.Navigating += callback;
            }

            Guards.PageLeaveGuard.MoveAfterFactoryGuard(current);
        }
    }

    private async Task CheckRemovalAsync(NavigatingFromEventArgs args)
    {
        if (args.Cancel || args.NavigationType is NavigationType.Push or NavigationType.PushModal ||
            _session.CurrentStack is not { } stack || _observed is not { } owner)
        {
            return;
        }

        using var lifetime = CancellationTokenSource.CreateLinkedTokenSource(_session.AttachmentToken, NavigationToken);
        var token = lifetime.Token;
        if (args.NavigationType == NavigationType.Replace)
        {
            await RegionGuards.CheckChildrenAsync(this, owner, args, token);
            return;
        }

        var history = args.NavigationType == NavigationType.PopModal ? stack.ModalStack : stack.NavigationStack;
        for (var index = history.Count - 1; index >= 0 && !args.Cancel; index--)
        {
            var page = history[index];
            if (page == args.DestinationPage)
            {
                break;
            }

            await RegionGuards.CheckChildrenAsync(this, page, args, token);
        }
    }

    internal bool HasActiveRegionIn(Control pane) => _active is { IsVisible: true } active && active.BelongsTo(pane);

    internal void Activate(RegionNode node)
    {
        if (_active is not null && _active.Owner == node.Owner)
        {
            _active.LastActive = false;
        }

        node.LastActive = true;
        _active = node;
        _session.Region?.Activate();
        _session.Publish();
    }

    internal async Task ForwardNativeBackAsync(NavigatingFromEventArgs args)
    {
        var attachment = _session.AttachmentToken;
        ForwardingBack = true;
        try
        {
            RefreshForwardCommands();
            args.Cancel = await TryGoBackAsync(attachment) != NavigationResult.NoHistory;
        }
        finally
        {
            ForwardingBack = false;
            RefreshForwardCommands();
        }
    }

    internal void RefreshForwardCommands()
    {
        for (var index = _children.Count - 1; index >= 0; index--)
        {
            // A CanExecuteChanged handler can dispose regions while notifications are being delivered.
            if (index >= _children.Count)
            {
                continue;
            }

            var region = _children[index].Region;
            region.RefreshForwardCommand();
            region.Session.Regions?.RefreshForwardCommands();
        }
    }

    internal async Task<NavigationResult> GoBackAsync(CancellationToken token)
    {
        var result = await TryGoBackAsync(token).ConfigureAwait(false);
        return result == NavigationResult.NoHistory
            ? await _session.Navigator.GoBackInStackAsync(token).ConfigureAwait(false)
            : result;
    }

    private async Task<NavigationResult> TryGoBackAsync(CancellationToken token)
    {
        if (!Dispatcher.UIThread.CheckAccess())
        {
            return await Dispatcher.UIThread.InvokeAsync(() => TryGoBackAsync(token));
        }

        token.ThrowIfCancellationRequested();
        if (_session.TryDismissTop() is { } dismissal)
        {
            return dismissal;
        }

        return _active is { IsVisible: true } active
            ? await active.Region.GoBackAsync(token)
            : NavigationResult.NoHistory;
    }

    private void OnPageRemoved(Page page, object order)
    {
        for (var index = _children.Count - 1; index >= 0; index--)
        {
            var node = _children[index];
            if (node.Owner == page)
            {
                node.Remove();
                _session.Pages.Discard(node, order);
            }
        }
    }

    internal void Remove(RegionNode node)
    {
        _children.Remove(node);
        if (_active == node)
        {
            _active = null;
            _session.Publish();
        }
    }
}

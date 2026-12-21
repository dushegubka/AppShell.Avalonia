namespace AppShell.Avalonia.Navigation.Regions;

using Contracts;
using Events;
using Events.Delivery;
using Guards;
using Panes;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Controls;

/// <summary>One region's link to its parent page and current native host.</summary>
internal sealed class RegionNode : IAsyncDisposable
{
    private const string DuplicateHost = "A region cannot be attached to two navigation controls at the same time.";
    private RegionCollection _collection;
    private IDisposable? _events;
    private readonly List<Visual> _ancestors = [];
    private bool _clearingRoot;
    private bool _hasPanes;

    internal bool ParentNavigating => Parent.Session.Region?._clearingRoot == true ||
                                      !_collection.ForwardingBack &&
                                      Parent.Session.CurrentStack?.IsNavigating == true ||
                                      Parent.Session.Region?.ParentNavigating == true;

    internal RegionNode(RegionCollection collection, NavigationRegion region, Page owner)
    {
        _collection = collection;
        Region = region;
        Owner = owner;
    }

    internal bool LastActive { get; set; }
    internal NavigationRegion Parent => _collection.Context;
    internal NavigationRegion Region { get; }
    internal NavigationPage? Host { get; private set; }
    internal Page Owner { get; }

    internal bool IsConnected => Region.Session.AttachedShell is not null &&
                                 Session.NavigationContext.ActivePageOf(Parent.Session.CurrentStack) == Owner;

    internal bool IsVisible => Host is { IsEffectivelyVisible: true } && IsConnected;

    internal bool CanClearRoot => Host is { StackDepth: 1 } host && AppShell.GetClearRootOnBack(host);

    internal void Connect(NavigationPage host, AppShell shell)
    {
        if (Region.Session.AttachedShell is not null)
        {
            if (Host == host)
            {
                return;
            }

            throw new InvalidOperationException(DuplicateHost);
        }

        var previous = Host;
        Region.Session.OnRegionAttached();
        Region.Session.Attach(shell);
        Host = host;
        try
        {
            if (previous is not null && previous != host)
            {
                Region.Session.TransferRegionStack(previous, host);
            }
        }
        catch
        {
            Host = previous;
            Region.Session.Detach(shell);
            throw;
        }

        Region.Session.Navigation.Changed += OnChanged;
        for (Visual? visual = host; visual is not null && visual != shell; visual = visual.GetVisualParent())
        {
            _ancestors.Add(visual);
            _hasPanes |= visual is Control control && Pane.GetState(control) is not null;
            visual.PropertyChanged += HostChanged;
        }

        Region.Session.UpdateSelection();
        Region.Connected();
    }

    internal void Disconnect(NavigationPage host)
    {
        if (Host != host || Region.Session.AttachedShell is not { } shell)
        {
            return;
        }

        Region.Session.Navigation.Changed -= OnChanged;
        foreach (var visual in _ancestors)
        {
            visual.PropertyChanged -= HostChanged;
        }

        _ancestors.Clear();
        _hasPanes = false;
        Region.Disconnected();
        Region.Session.Detach(shell);
        Parent.Session.Publish();
    }

    private void HostChanged(object? sender, AvaloniaPropertyChangedEventArgs args)
    {
        if (args.Property == Pane.StateProperty && args.NewValue is not null)
        {
            _hasPanes = true;
        }

        if (args.Property == Visual.IsVisibleProperty)
        {
            if (_hasPanes && args.NewValue is true && sender is Control child &&
                Pane.GetState(child) is { IsSelected: true } && !_collection.HasActiveRegionIn(child))
            {
                Activate();
            }

            Dispatcher.UIThread.Post(RefreshVisibility, DispatcherPriority.Loaded);
        }
    }

    private void RefreshVisibility()
    {
        if (Region.Session.AttachedShell is not null)
        {
            Region.Session.RefreshLifecycle();
            Parent.Session.Publish();
        }
    }

    private void OnChanged(object? sender, NavigationSnapshot args) => Parent.Session.Publish();

    internal void Reparent(RegionCollection owner, NavigationEventSource? events)
    {
        _collection = owner;
        ObserveEvents(events);
    }

    internal void ObserveEvents(NavigationEventSource? source)
    {
        if (source?.Wants<RegionNavigationEvent>() == true)
        {
            _events ??= Region.NavigationEvents.Subscribe<ShellNavigationEvent>(ForwardEvent);
        }
        else
        {
            _events?.Dispose();
            _events = null;
        }
    }

    private void ForwardEvent(ShellNavigationEvent change) =>
        Parent.Session.EventSource?.Publish(change as RegionNavigationEvent ??
                                            new RegionNavigationEvent(Region.Id, change));

    internal bool BelongsTo(Control pane) => _ancestors.Contains(pane);

    internal void ActivateAfterOpen()
    {
        if (_hasPanes && IsConnected)
        {
            // Validate the entire path first. A hidden container outside a pane can be intentional.
            foreach (var visual in _ancestors)
            {
                if (!visual.IsVisible &&
                    (visual is not Control child || Pane.GetState(child) is not NavigationPane { CanSelect: true }))
                {
                    return;
                }
            }

            for (var index = _ancestors.Count - 1; index >= 0; index--)
            {
                if (_ancestors[index] is Control child)
                {
                    Pane.GetState(child)?.Select();
                }
            }
        }

        Activate();
    }

    internal void Activate()
    {
        if (IsVisible)
        {
            _collection.Activate(this);
        }
    }

    internal async Task<NavigationResult> BackAtRootAsync(CancellationToken token)
    {
        if (!CanClearRoot || Host is not { CurrentPage: { } page } host)
        {
            return NavigationResult.NoHistory;
        }

        var attachment = Region.Session.AttachmentToken;
        _clearingRoot = true;
        try
        {
            Region.Session.Regions?.RefreshForwardCommands();
            return attachment.IsCancellationRequested || Host != host || host.CurrentPage != page
                ? NavigationResult.Rejected
                : await ClearRootAsync(host, page, token);
        }
        finally
        {
            _clearingRoot = false;
            Region.Session.Regions?.RefreshForwardCommands();
        }
    }

    private async Task<NavigationResult> ClearRootAsync(NavigationPage host, Page page, CancellationToken token)
    {
        using var lifetime = CancellationTokenSource.CreateLinkedTokenSource(token, Region.Session.AttachmentToken);
        var args = new NavigatingFromEventArgs(null, NavigationType.Pop);
        await PageRemovalGuard.CheckPageAsync(Region.Session, page, args, lifetime.Token);
        var allowed = !args.Cancel;
        token.ThrowIfCancellationRequested();
        if (!allowed || !CanClearRoot || lifetime.IsCancellationRequested || Host != host || host.CurrentPage != page ||
            host.IsNavigating || host.ModalStack.Count != 0)
        {
            return NavigationResult.Rejected;
        }

        host.RemovePage(page);
        return NavigationResult.Completed;
    }

    public async ValueTask DisposeAsync()
    {
        try
        {
            await Region.DisposeFromOwnerAsync().ConfigureAwait(false);
        }
        finally
        {
            Region.Session.ReleasingParent = null;
        }
    }

    internal void Remove()
    {
        if (Host is { } host)
        {
            Disconnect(host);
        }

        ObserveEvents(null);
        _collection.Remove(this);
        Host = null;
        Region.Session.Region = null;
    }
}

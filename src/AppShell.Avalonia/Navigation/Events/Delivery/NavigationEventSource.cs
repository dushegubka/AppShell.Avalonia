namespace AppShell.Avalonia.Navigation.Events.Delivery;

using global::AppShell.Avalonia.Notifications;
using global::Avalonia.Threading;
using Session;

/// <summary>Copy on subscription changes, never during delivery. An observer cannot veto a transition.</summary>
internal sealed class NavigationEventSource : INavigationEvents
{
    private readonly NavigationContext _session;
    private readonly DestinationCatalog _pages;
    private volatile EventSubscription[] _listeners = [];
    private volatile NavigationTracker? _tracker;
    private bool _closed;
    private HashSet<Task>? _pending;

    internal void Track(Task completion)
    {
        var pending = _pending ??= [];
        lock (pending)
        {
            pending.Add(completion);
        }

        _ = ForgetWhenCompleteAsync(pending, completion);
    }

    private static async Task ForgetWhenCompleteAsync(HashSet<Task> pending, Task completion)
    {
        await completion.ConfigureAwait(false);
        lock (pending)
        {
            pending.Remove(completion);
        }
    }

    internal bool IsExecutingHandler()
    {
        if (EventRun.CurrentSubscription is not { } current || _pending is not { } pending)
        {
            return false;
        }

        lock (pending)
        {
            return pending.Contains(current);
        }
    }

    internal Task WhenDrainedAsync()
    {
        if (_pending is not { } pending)
        {
            return Task.CompletedTask;
        }

        lock (pending)
        {
            return Task.WhenAll(pending);
        }
    }

    internal NavigationEventSource(NavigationContext session)
    {
        _session = session;
        _pages = new DestinationCatalog(session);
    }

    internal Regions.RegionNode? Region => _session.Region;

    internal NavigationTracker? Tracker => _tracker;

    public IDisposable Subscribe<TEvent>(Action<TEvent> handler) where TEvent : ShellNavigationEvent =>
        Add(handler, null);

    public IObservable<TEvent> Observe<TEvent>() where TEvent : ShellNavigationEvent =>
        new NavigationStream<TEvent>(this);

    internal IDisposable Add<TEvent>(Action<TEvent> handler, Action? completed) where TEvent : ShellNavigationEvent
    {
        ArgumentNullException.ThrowIfNull(handler);
        Dispatcher.UIThread.VerifyAccess();
        ObjectDisposedException.ThrowIf(_closed || _session.IsDisposed, this);
        var subscription = new EventSubscription(this, typeof(TEvent), item => handler((TEvent)item), completed);
        _listeners = [.. _listeners, subscription];
        if (_tracker is null)
        {
            _tracker = new NavigationTracker(_pages, this);
            _session.Pages.KeyReleased += OnKeyReleased;
            _tracker.UpdateSections(_session.AttachedShell);
        }
        else
        {
            _tracker.UpdateSubscriptions();
        }

        _session.Regions?.RefreshEvents(this);
        return subscription;
    }

    private void OnKeyReleased(global::Avalonia.Controls.Page page, Pages.ShellPageKey key, bool transitionEnded)
    {
        if (transitionEnded
                ? Wants<PagePopped>() || Wants<PageReplaced>() || Wants<NavigationFailed>()
                : Wants<PageRemoved>() || Wants<NavigationRejected>() || Wants<NavigationFailed>())
        {
            _pages.RememberKey(page, key);
        }
    }

    internal void Remove(EventSubscription listener)
    {
        if (!Dispatcher.UIThread.CheckAccess())
        {
            Dispatcher.UIThread.Post(() => Remove(listener));
            return;
        }

        var index = Array.IndexOf(_listeners, listener);
        if (index < 0)
        {
            return;
        }

        if (_listeners.Length == 1)
        {
            _listeners = [];
            _session.Regions?.RefreshEvents(this);
            _session.Pages.KeyReleased -= OnKeyReleased;
            _tracker?.Dispose();
            _tracker = null;
            return;
        }

        var reduced = new EventSubscription[_listeners.Length - 1];
        Array.Copy(_listeners, reduced, index);
        Array.Copy(_listeners, index + 1, reduced, index, reduced.Length - index);
        _listeners = reduced;
        _session.Regions?.RefreshEvents(this);
        _tracker?.UpdateSubscriptions();
    }

    internal bool Wants<TEvent>() where TEvent : ShellNavigationEvent
    {
        foreach (var listener in _listeners)
        {
            if (listener.Accepts(typeof(TEvent)))
            {
                return true;
            }
        }

        return false;
    }

    internal void Publish(ShellNavigationEvent value)
    {
        foreach (var listener in _listeners)
        {
            try
            {
                listener.Deliver(value);
            }
            catch (Exception error)
            {
                ObserverDelivery.Report(error);
            }
        }
    }

    internal void Close()
    {
        _closed = true;
        _session.Pages.KeyReleased -= OnKeyReleased;
        _tracker?.Dispose();
        _tracker = null;
        var listeners = _listeners;
        _listeners = [];
        foreach (var listener in listeners)
        {
            try
            {
                listener.Complete();
            }
            catch (Exception error)
            {
                ObserverDelivery.Report(error);
            }
        }
    }
}

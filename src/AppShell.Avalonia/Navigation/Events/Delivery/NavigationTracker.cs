namespace AppShell.Avalonia.Navigation.Events.Delivery;

using global::Avalonia.Controls;
using global::Avalonia.Threading;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Controls.Sections;
using Contracts;

/// <summary>Observes the sections of exactly one window while it has subscribers.</summary>
internal sealed class NavigationTracker : IDisposable
{
    private readonly NavigationEventSource _events;
    private readonly DestinationCatalog _pages;
    private readonly Dictionary<NavigationPage, SectionTracker> _sections = new(ReferenceEqualityComparer.Instance);
    private IReadOnlyList<ShellNavigationItem>? _items;
    private (NavigationPage Section, Page Page, bool Modal)? _from;
    private (NavigationPage Section, Page Page, bool Modal)? _target;
    private bool _dispatching;
    private long _pendingOverflows;

    internal NavigationTracker(DestinationCatalog pages, NavigationEventSource events)
    {
        _events = events;
        _pages = pages;
    }

    internal bool ObservesReselection => _events.Wants<SectionReselected>();
    private bool ObservesRejections => _events.Wants<NavigationRejected>();

    internal void UpdateSubscriptions()
    {
        foreach (var observer in _sections.Values)
        {
            observer.RefreshSubscriptions();
        }
    }

    internal void UpdateSections(AppShell? shell)
    {
        if (_events.Region is { } region)
        {
            var host = shell is null ? null : region.Host;
            foreach (var (page, observer) in _sections)
            {
                if (page != host)
                {
                    observer.Dispose();
                    _sections.Remove(page);
                }
            }

            if (host is not null && !_sections.ContainsKey(host))
            {
                _sections.Add(host, new SectionTracker(host, _events, _pages));
            }

            return;
        }

        var items = shell?.NavigationItems;
        if (ReferenceEquals(items, _items))
        {
            return;
        }

        _items = items;
        foreach (var (section, observer) in _sections)
        {
            if (items is null || !Contains(items, section))
            {
                observer.Dispose();
                _sections.Remove(section);
            }
        }

        if (items is null)
        {
            return;
        }

        for (var index = 0; index < items.Count; index++)
        {
            var section = items[index].Section;
            if (!_sections.ContainsKey(section))
            {
                _sections.Add(section, new SectionTracker(section, _events, _pages));
            }
        }
    }

    private static bool Contains(IReadOnlyList<ShellNavigationItem> items, NavigationPage section)
    {
        for (var index = 0; index < items.Count; index++)
        {
            if (items[index].Section == section)
            {
                return true;
            }
        }

        return false;
    }

    internal void SelectionChanged(NavigationPage? previous, NavigationPage? current)
    {
        if (previous is not null && current is not null && _events.Wants<SectionChanged>())
        {
            _events.Publish(new SectionChanged(DestinationCatalog.Id(previous), DestinationCatalog.Id(current)));
        }
    }

    internal void Reselected(NavigationPage section)
    {
        if (ObservesReselection)
        {
            _events.Publish(new SectionReselected(DestinationCatalog.Id(section)));
        }
    }

    internal void Reset(NavigationPage section)
    {
        if (_events.Wants<SectionReset>())
        {
            _events.Publish(new SectionReset(DestinationCatalog.Id(section)));
        }
    }

    // ShellNavigation serializes requests. Materialize identities only for an actual rejection or failure.
    internal void Begin(NavigationPage? section)
    {
        _dispatching = _events.Wants<NavigationRejected>() || _events.Wants<NavigationFailed>();
        if (_dispatching && section is not null && Session.NavigationContext.ActivePageOf(section) is { } page)
        {
            _from = (section, page, section.ModalStack.Count > 0);
        }
    }

    internal void Target(NavigationPage section, Page page)
    {
        if (_dispatching)
        {
            _target = (section, page, false);
        }
    }

    internal void ReportRejection(NavigationResult result)
    {
        if (!ObservesRejections)
        {
            return;
        }

        if (Dispatcher.UIThread.CheckAccess())
        {
            Reject(_events.Owner.ObservedSection, result);
        }
        else if (result == NavigationResult.QueueFull)
        {
            PostOverflow();
        }
        else
        {
            PostRejection(result);
        }
    }

    private void PostRejection(NavigationResult result) =>
        Dispatcher.UIThread.Post(() => Reject(_events.Owner.ObservedSection, result));

    // A burst of rejected background requests must not turn into an unbounded dispatcher queue.
    private void PostOverflow()
    {
        if (Interlocked.Increment(ref _pendingOverflows) == 1)
        {
            Dispatcher.UIThread.Post(DeliverOverflows);
        }
    }

    private void DeliverOverflows()
    {
        const int BatchSize = 32;
        var count = Math.Min(Volatile.Read(ref _pendingOverflows), BatchSize);
        for (var index = 0; index < count; index++)
        {
            if (_events.Tracker != this || !ObservesRejections)
            {
                Interlocked.Exchange(ref _pendingOverflows, 0);
                return;
            }

            Reject(_events.Owner.ObservedSection, NavigationResult.QueueFull);
        }

        if (Interlocked.Add(ref _pendingOverflows, -count) > 0)
        {
            Dispatcher.UIThread.Post(DeliverOverflows, DispatcherPriority.Background);
        }
    }

    private void Reject(NavigationPage? section, NavigationResult result)
    {
        if (_events.Wants<NavigationRejected>())
        {
            _events.Publish(new NavigationRejected(_pages.Current(section), null, result));
        }
    }

    internal void Finish(NavigationResult status, Exception? error = null)
    {
        if (!_dispatching)
        {
            return;
        }

        var from = _from;
        var target = _target;
        _from = _target = null;
        _dispatching = false;
        if (error is not null)
        {
            if (error is not OperationCanceledException && _events.Wants<NavigationFailed>())
            {
                _events.Publish(new NavigationFailed(Describe(from), Describe(target), error));
            }
        }
        else if (status != NavigationResult.Completed && _events.Wants<NavigationRejected>())
        {
            _events.Publish(new NavigationRejected(Describe(from), Describe(target), status));
        }
    }

    private PageDestination? Describe((NavigationPage Section, Page Page, bool Modal)? value) =>
        value is { } location ? _pages.Describe(location.Section, location.Page, location.Modal, removed: true) : null;

    public void Dispose()
    {
        _from = _target = null;
        UpdateSections(null);
    }
}

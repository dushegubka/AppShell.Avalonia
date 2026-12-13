namespace AppShell.Avalonia.Navigation.Events.Delivery;

using global::Avalonia.Controls;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Controls.Sections;
using Contracts;

/// <summary>Observes the sections of exactly one window while it has subscribers.</summary>
internal sealed class NavigationTracker : IDisposable
{
    private readonly NavigationEventSource _events;
    private readonly DestinationCatalog _pages;
    private readonly Dictionary<ShellSection, SectionTracker> _sections = new(ReferenceEqualityComparer.Instance);
    private IReadOnlyList<ShellNavigationItem>? _items;
    private (ShellSection Section, Page Page, bool Modal)? _from;
    private (ShellSection Section, Page Page, bool Modal)? _target;
    private bool _dispatching;

    internal NavigationTracker(DestinationCatalog pages, NavigationEventSource events)
    {
        _events = events;
        _pages = pages;
    }

    internal bool ObservesReselection => _events.Wants<SectionReselected>();
    internal bool ObservesRejections => _events.Wants<NavigationRejected>();

    internal void UpdateSubscriptions()
    {
        foreach (var observer in _sections.Values)
        {
            observer.RefreshSubscriptions();
        }
    }

    internal void UpdateSections(AppShell? shell)
    {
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

    private static bool Contains(IReadOnlyList<ShellNavigationItem> items, ShellSection section)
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

    internal void SelectionChanged(ShellSection? previous, ShellSection? current)
    {
        if (previous is not null && current is not null && _events.Wants<SectionChanged>())
        {
            _events.Publish(new SectionChanged(DestinationCatalog.Id(previous), DestinationCatalog.Id(current)));
        }
    }

    internal void Reselected(ShellSection section)
    {
        if (ObservesReselection)
        {
            _events.Publish(new SectionReselected(DestinationCatalog.Id(section)));
        }
    }

    internal void Reset(ShellSection section)
    {
        if (_events.Wants<SectionReset>())
        {
            _events.Publish(new SectionReset(DestinationCatalog.Id(section)));
        }
    }

    // ShellNavigation serializes requests. Materialize identities only for an actual rejection or failure.
    internal void Begin(ShellSection? section)
    {
        _dispatching = _events.Wants<NavigationRejected>() || _events.Wants<NavigationFailed>();
        if (_dispatching && section is not null && Session.AppShellSession.ActivePageOf(section) is { } page)
        {
            _from = (section, page, section.ModalStack.Count > 0);
        }
    }

    internal void Target(ShellSection section, Page page)
    {
        if (_dispatching)
        {
            _target = (section, page, false);
        }
    }

    internal void Reject(ShellSection? section, NavigationResult result)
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

    private PageDestination? Describe((ShellSection Section, Page Page, bool Modal)? value) =>
        value is { } location ? _pages.Describe(location.Section, location.Page, location.Modal, removed: true) : null;

    public void Dispose()
    {
        _from = _target = null;
        UpdateSections(null);
    }
}

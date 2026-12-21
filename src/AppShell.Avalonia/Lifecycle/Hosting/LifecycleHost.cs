namespace AppShell.Avalonia.Lifecycle.Hosting;

using global::Avalonia;
using global::Avalonia.Controls;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Controls.Sections;
using global::AppShell.Avalonia.Navigation.Session;

/// <summary>Tracks only owners that have actually become current in this session.</summary>
internal sealed class LifecycleHost : IDisposable
{
    private NavigationContext _session;

    private readonly Dictionary<Page, (NavigationPage Section, ShellLifecycle Life)> _owners =
        new(ReferenceEqualityComparer.Instance);

    private readonly LifecycleEnvironment _environment;
    private bool _updating;
    private bool _dirty;

    internal LifecycleHost(NavigationContext session)
    {
        _session = session;
        _environment = new LifecycleEnvironment(Refresh);
        session.Pages.Releasing += Release;
    }

    internal void TransferTo(NavigationContext session)
    {
        // A scope created by the original session cannot outlive that session.
        foreach (var owner in _owners.Keys.ToArray())
        {
            if (_session.Pages.HasLifetime(owner))
            {
                Release(owner);
            }
        }

        _session.Pages.Releasing -= Release;
        _session = session;
        _session.Pages.Releasing += Release;
        foreach (var (owner, registration) in _owners)
        {
            registration.Life.WindowLifetime = session.WindowSession.WindowToken;
            registration.Life.StackLifetime = session.WindowToken;
            if (owner != registration.Section)
            {
                session.Pages.ObserveLifecycle(registration.Section, owner);
            }
        }
    }

    internal void ChangeWindow(CancellationToken lifetime)
    {
        foreach (var registration in _owners.Values)
        {
            registration.Life.WindowLifetime = lifetime;
        }
    }

    internal void TransferStack(NavigationPage previous, NavigationPage next)
    {
        Release(previous);
        foreach (var (page, registration) in _owners)
        {
            if (registration.Section == previous)
            {
                _owners[page] = (next, registration.Life);
            }
        }
    }

    internal void Refresh()
    {
        if (_updating)
        {
            _dirty = true;
            return;
        }

        _updating = true;
        try
        {
            do
            {
                _dirty = false;
                Reconcile();
            } while (_dirty && !_session.IsDisposed);
        }
        finally
        {
            _updating = false;
        }
    }

    private void Reconcile()
    {
        if (_session.IsDisposed)
        {
            return;
        }

        var shell = _session.AttachedShell;
        _environment.Observe(shell is null ? null : TopLevel.GetTopLevel(shell));
        var section = _session.Region is { IsVisible: false } ? null : _session.ObservedSection;
        if (section?.IsNavigating == true)
        {
            return;
        }

        var current = NavigationContext.ActivePageOf(section);
        var environment = _environment.State with { HasModalOverlay = _session.Overlays.Host?.HasModal == true };
        // A callback can synchronously close a page or change the selection.
        foreach (var (owner, registration) in _owners)
        {
            if (owner == section || owner == current)
            {
                continue;
            }

            registration.Life.Update(environment with { IsSectionSelected = registration.Section == section });
            if (_dirty || _session.IsDisposed)
            {
                return;
            }
        }

        if (section is null)
        {
            return;
        }

        var active = environment with { IsSectionSelected = true, IsCurrent = true };
        Activate(section, section, active);
        if (current is not null && !_dirty && !_session.IsDisposed)
        {
            Activate(section, current, active);
        }
    }

    private void Activate(NavigationPage section, Page owner, LifecycleState state)
    {
        var next = AppShell.GetLifecycle(owner);
        if (_owners.TryGetValue(owner, out var previous))
        {
            if (ReferenceEquals(previous.Life, next))
            {
                previous.Life.Update(state);
                return;
            }

            Release(owner);
        }

        if (next is null || next.IsRemoved)
        {
            return;
        }

        next.WindowLifetime = _session.WindowSession.WindowToken;
        next.StackLifetime = _session.WindowToken;
        next.RegionContext = _session.Region is null ? null : _session;
        next.Bind(_session.WindowSession.Overlays.Clock);
        _owners.Add(owner, (section, next));
        owner.PropertyChanged += OnBindingChanged;
        if (owner != section)
        {
            _session.Pages.ObserveLifecycle(section, owner);
        }

        next.Update(state);
    }

    private void OnBindingChanged(object? sender, AvaloniaPropertyChangedEventArgs change)
    {
        if (change.Property == AppShell.LifecycleProperty && sender is Page page &&
            _owners.TryGetValue(page, out var previous) && !ReferenceEquals(previous.Life, AppShell.GetLifecycle(page)))
        {
            Release(page);
            Refresh();
        }
    }

    internal void ReconcileSections(IReadOnlyList<ShellNavigationItem> items)
    {
        foreach (var section in _owners.Keys.OfType<ShellSection>().ToArray())
        {
            if (!items.Any(item => item.Section == section))
            {
                Release(section);
            }
        }
    }

    private void Release(Page owner, object? order = null)
    {
        if (_owners.Remove(owner, out var lifecycle))
        {
            owner.PropertyChanged -= OnBindingChanged;
            var drain = lifecycle.Life.Remove();
            lifecycle.Life.RegionContext = null;
            if (!drain.IsCompletedSuccessfully)
            {
                lifecycle.Life.IsDraining = true;
                _session.Pages.Discard(new LifecycleDrain(drain), order ?? _session.Pages.ReleaseOrder(owner));
            }
        }
    }

    public void Dispose()
    {
        _session.Pages.Releasing -= Release;
        _environment.Dispose();
        foreach (var owner in _owners.Keys.ToArray())
        {
            Release(owner);
        }
    }
}

namespace AppShell.Avalonia.Navigation.Lifetimes;

using global::AppShell.Avalonia.Notifications;
using global::AppShell.Avalonia.Navigation.Session;
using System.Runtime.CompilerServices;
using global::Avalonia;
using global::Avalonia.Controls;
using global::AppShell.Avalonia.Controls.Sections;
using global::AppShell.Avalonia.Navigation.Guards;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Overlays.Hosting;

/// <summary>Tracks factory-owned resources against the actual native navigation stacks.</summary>
internal sealed class PageLifetimes
{
    private readonly Dictionary<Page, OwnedPage> _owned = new(ReferenceEqualityComparer.Instance);
    private readonly HashSet<NavigationPage> _observedSections = new(ReferenceEqualityComparer.Instance);
    private readonly HashSet<Page> _pendingStackRemovals = new(ReferenceEqualityComparer.Instance);
    private readonly HashSet<Page> _removingStackPages = new(ReferenceEqualityComparer.Instance);
    private HashSet<Page>? _stackPages;
    private readonly NavigationContext _session;
    private PageReleaseQueue? _releases;
    private ConditionalWeakTable<NavigationPage, DetachedPageOptions>? _detachedOptions;

    internal PageLifetimes(NavigationContext session)
    {
        _session = session;
    }

    public event EventHandler<Exception>? CleanupFailed;

    internal event Action<Page, object>? Releasing;
    internal event Action<Page, ShellPageKey, bool>? KeyReleased;

    internal void ObserveLifecycle(NavigationPage section, Page page)
    {
        if (!_owned.ContainsKey(page))
        {
            _owned.Add(page, new OwnedPage(section, null, null, null));
            Observe(section);
        }
    }

    internal void ClearSubscribers() => CleanupFailed = null;

    internal void ReportFailure(Exception exception) => ObserverDelivery.Notify(CleanupFailed, this, exception);

    internal bool IsReleaseQueueFull => _releases?.IsFull == true;

    public Task WhenReleasedAsync() => Volatile.Read(ref _releases)?.WhenReleasedAsync() ?? Task.CompletedTask;

    internal static IAsyncDisposable? GetFactoryPageLifetime(Page page, IAsyncDisposable? scope)
    {
        var pageLifetime = page switch
        {
            IAsyncDisposable asynchronous => asynchronous,
            IDisposable synchronous => new SynchronousPageLifetime(synchronous),
            _ => null
        };

        if (pageLifetime is null)
        {
            return scope;
        }

        return scope is null ? pageLifetime : new ScopedPageLifetime(pageLifetime, scope);
    }

    public Func<NavigatingFromEventArgs, Task>? FindGuard(Page page) => FindLeaveCallback(page)?.Handler;

    internal PageLeaveCallback? FindLeaveCallback(Page page) =>
        _owned.TryGetValue(page, out var owned) ? owned.Guard : null;

    public bool IsTracked(Page page) => _owned.ContainsKey(page);

    internal bool HasLifetime(Page page) => _owned.TryGetValue(page, out var owned) && owned.Lifetime is not null;

    internal OwnedPage? GetEntry(Page? page) =>
        page is not null && _owned.TryGetValue(page, out var owned) ? owned : null;

    public PageOptions? GetOptions(Page? page) => GetEntry(page)?.Options;

    public bool Owns(ShellPageScope scope, Page page) =>
        _owned.TryGetValue(page, out var owned) && ReferenceEquals(scope, owned.Scope);

    public ShellPageScope GetScope(NavigationPage section, Page page, OverlayServices overlays)
    {
        if (_owned.TryGetValue(page, out var owned))
        {
            if (owned.Scope is { } existing)
            {
                return existing;
            }
        }

        var scope = new ShellPageScope(page, overlays);
        _owned[page] = owned is null
            ? new OwnedPage(section, null, null, null, scope)
            : owned with { Scope = scope };
        Observe(section);
        return scope;
    }

    public bool Track(NavigationPage section, Page page, ShellPageContent content, CancellationToken hostToken,
        Action? onRemoved = null, bool removeOnSectionRemoval = false, PageOptions? options = null,
        object? destination = null)
    {
        if (content.Lifetime is null && content.CanLeaveAsync is null && onRemoved is null &&
            options?.Key is null && options?.Transitions is null && options?.Group is null)
        {
            return false;
        }

        var guard = content.CanLeaveAsync is { } canLeave ? new PageLeaveCallback(canLeave, hostToken) : null;

        // A lazy root can become current before its factory has finished transferring ownership.
        _owned.TryGetValue(page, out var existing);
        _owned[page] = new OwnedPage(section, content.Lifetime, guard, onRemoved, existing?.Scope,
            RemoveOnSectionRemoval: removeOnSectionRemoval, Options: options,
            Destination: options?.Key is null ? null : destination);
        if (guard is not null)
        {
            page.Navigating += guard.Handler;
            PageLeaveGuard.MoveAfterFactoryGuard(page);
        }

        Observe(section);
        return true;
    }

    internal void StopObserving(NavigationPage previous)
    {
        if (_observedSections.Remove(previous))
        {
            previous.PageRemoved -= OnPageRemoved;
            previous.PropertyChanged -= OnSectionChanged;
        }
    }

    internal void ReconcileTransfer(NavigationPage previous, NavigationPage next, IReadOnlyList<Page> history)
    {
        foreach (var page in history)
        {
            if (!_owned.TryGetValue(page, out var entry))
            {
                continue;
            }

            if (next.NavigationStack.Contains(page))
            {
                _owned[page] = entry with { Section = next };
                Observe(next);
            }
            else if (previous.NavigationStack.Contains(page))
            {
                Observe(previous);
            }
            else
            {
                Release(page);
            }
        }
    }

    private void Observe(NavigationPage section)
    {
        if (_observedSections.Add(section))
        {
            section.PropertyChanged += OnSectionChanged;
            section.PageRemoved += OnPageRemoved;
        }
    }

    public void Reconcile(IReadOnlyList<ShellNavigationItem> items)
    {
        RestoreDetachedOptions(items);
        foreach (var section in _observedSections.ToArray())
        {
            if (!items.Any(item => ReferenceEquals(item.Section, section)))
            {
                ReleaseSection(section);
            }
        }
    }

    private void RestoreDetachedOptions(IReadOnlyList<ShellNavigationItem> items)
    {
        if (_detachedOptions is not { } detached)
        {
            return;
        }

        foreach (var item in items)
        {
            if (!detached.TryGetValue(item.Section, out var saved))
            {
                continue;
            }

            detached.Remove(item.Section);
            saved.StopObserving(item.Section);
            foreach (var page in item.Section.NavigationStack)
            {
                if (saved.Find(page) is { } entry)
                {
                    _owned[page] = _owned.TryGetValue(page, out var owned)
                        ? owned with { Options = entry.Options, Destination = entry.Destination }
                        : entry;
                    Observe(item.Section);
                }
            }
        }

        if (!detached.Any())
        {
            _detachedOptions = null;
        }
    }

    private static bool IsSessionBound(OwnedPage entry) =>
        entry is { Lifetime: not null } or { Guard: not null } or { OnRemoved: not null } ||
        entry.Options?.Group is not null;

    internal bool HasSessionPages(NavigationPage stack) =>
        _owned.Values.Any(entry => ReferenceEquals(entry.Section, stack) && IsSessionBound(entry));

    internal void RemoveSessionPages()
    {
        foreach (var section in _observedSections.ToArray())
        {
            // Keep the declarative prefix only. Pages above an owned entry may depend on it.
            var stack = section.NavigationStack;
            for (var index = 0; index < stack.Count; index++)
            {
                if (GetEntry(stack[index]) is not { } entry ||
                    !IsSessionBound(entry))
                {
                    continue;
                }

                for (var remove = stack.Count - 1; remove >= index; remove--)
                {
                    var depth = section.StackDepth;
                    var page = stack[remove];
                    try
                    {
                        RemoveFromStackAndRelease(section, page);
                    }
                    catch (Exception error) when (section.StackDepth < depth)
                    {
                        // NavigatedFrom can fail after Avalonia has already committed the removal.
                        Release(page);
                        ReportFailure(error);
                    }
                }

                break;
            }
        }
    }

    public void ReleaseAll()
    {
        if (_detachedOptions is { } detached)
        {
            foreach (var (section, saved) in detached)
            {
                saved.StopObserving(section);
            }

            _detachedOptions = null;
        }

        foreach (var page in _owned.Keys.ToArray())
        {
            Release(page);
        }
    }

    public void Discard(IAsyncDisposable? lifetime, object? order = null)
    {
        if (lifetime is not null)
        {
            (_releases ??= new PageReleaseQueue(_session)).Enqueue(order ?? this, lifetime);
        }
    }

    internal object ReleaseOrder(Page page) =>
        GetEntry(page) is { } entry ? OrderOf(entry) : page;

    private static object OrderOf(OwnedPage entry) => (object?)entry.Options?.Group ?? entry.Section;

    private void OnPageRemoved(object? sender, PageRemovedEventArgs args) => Release(args.Page);

    private void OnSectionChanged(object? sender, AvaloniaPropertyChangedEventArgs args)
    {
        if (sender is not NavigationPage section ||
            args.Property != NavigationPage.IsNavigatingProperty && args.Property != NavigationPage.ContentProperty ||
            section.IsNavigating)
        {
            return;
        }

        // A single navigation can remove several pages. Index a deep stack once rather than
        // searching it separately for each scope. Release callbacks may navigate again.
        var top = section.StackTop;
        var modals = section.ModalStack;
        var depth = section.StackDepth;
        HashSet<Page>? retained = null;
        var searched = false;
        List<Page>? removed = null;
        foreach (var (page, owned) in _owned)
        {
            if (!ReferenceEquals(owned.Section, section) || _removingStackPages.Contains(page))
            {
                continue;
            }

            if (!_pendingStackRemovals.Contains(page))
            {
                if (ReferenceEquals(page, top) || modals.Count > 0 && modals.Contains(page))
                {
                    continue;
                }

                // Owners in another section never justify indexing this one.
                if (searched && depth > 1)
                {
                    retained ??= IndexStack(section);
                }

                searched = true;
                if (depth > 1 && (retained?.Contains(page) ?? section.HasStackPage(page)))
                {
                    continue;
                }
            }

            (removed ??= []).Add(page);
        }

        retained?.Clear();
        if (removed is null)
        {
            return;
        }

        foreach (var page in removed)
        {
            if (_pendingStackRemovals.Remove(page))
            {
                RemoveFromStackAndRelease(section, page);
            }
            else
            {
                Release(page, transitionEnded: args.Property == NavigationPage.IsNavigatingProperty);
            }
        }
    }

    private HashSet<Page> IndexStack(NavigationPage section)
    {
        var retained = _stackPages ??= new HashSet<Page>(ReferenceEqualityComparer.Instance);
        IEnumerable<Page> pages = section.Pages is Stack<Page> stack ? stack : section.NavigationStack;
        foreach (var page in pages)
        {
            if (_owned.ContainsKey(page))
            {
                retained.Add(page);
            }
        }

        return retained;
    }

    private void ReleaseSection(NavigationPage section)
    {
        foreach (var (page, owned) in _owned.Where(entry => ReferenceEquals(entry.Value.Section, section)).ToArray())
        {
            if (owned.RemoveOnSectionRemoval)
            {
                RemoveFromStackAndRelease(section, page);
            }
            else
            {
                Release(page);
                if (owned is { Options: not null, Lifetime: null, OnRemoved: null } &&
                    section.NavigationStack.Contains(page))
                {
                    // An eager section can be reinserted with its native stack still intact.
                    (_detachedOptions ??= new()).GetValue(section, static owner => new DetachedPageOptions(owner))
                        .Remember(page, owned);
                }
            }
        }
    }

    private void RemoveFromStackAndRelease(NavigationPage section, Page page)
    {
        if (_removingStackPages.Contains(page))
        {
            return;
        }

        if (!section.NavigationStack.Contains(page))
        {
            Release(page);
            return;
        }

        // Avalonia ignores RemovePage during a transition.
        if (section.IsNavigating)
        {
            _pendingStackRemovals.Add(page);
            return;
        }

        // Content changes before NavigatedFrom. Let the native removal finish before discarding the scope.
        _removingStackPages.Add(page);
        try
        {
            section.RemovePage(page);
        }
        finally
        {
            _removingStackPages.Remove(page);
            if (!section.NavigationStack.Contains(page))
            {
                Release(page);
            }
        }
    }

    private bool HasPages(NavigationPage section)
    {
        foreach (var entry in _owned.Values)
        {
            if (ReferenceEquals(entry.Section, section))
            {
                return true;
            }
        }

        return false;
    }

    public void Release(Page page, bool transitionEnded = false)
    {
        if (!_owned.Remove(page, out var owned))
        {
            return;
        }

        _pendingStackRemovals.Remove(page);
        if (owned.Guard is { } guard)
        {
            page.Navigating -= guard.Handler;
        }

        if (!HasPages(owned.Section))
        {
            owned.Section.PropertyChanged -= OnSectionChanged;
            owned.Section.PageRemoved -= OnPageRemoved;
            _observedSections.Remove(owned.Section);
        }

        if (owned.Options?.Key is { } key)
        {
            KeyReleased?.Invoke(page, key, transitionEnded);
        }

        var order = OrderOf(owned);
        Releasing?.Invoke(page, order);
        owned.Scope?.Close();
        owned.OnRemoved?.Invoke();
        Discard(owned.Lifetime, order);
        Discard(owned.Options?.Group?.Leave(), order);
    }
}

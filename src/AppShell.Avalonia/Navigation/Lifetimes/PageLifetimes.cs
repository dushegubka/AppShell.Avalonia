namespace AppShell.Avalonia.Navigation.Lifetimes;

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
    private Task _releaseTail = Task.CompletedTask;
    private ConditionalWeakTable<NavigationPage, DetachedPageOptions>? _detachedOptions;

    public event EventHandler<Exception>? CleanupFailed;

    internal event Action<Page>? Releasing;
    internal event Action<Page, ShellPageKey, bool>? KeyReleased;

    internal void ObserveLifecycle(NavigationPage section, Page page)
    {
        if (!_owned.ContainsKey(page))
        {
            _owned.Add(page, new OwnedPage(section, null, null, null));
            Observe(section);
        }
    }

    internal void ReportFailure(Exception exception) => CleanupFailed?.Invoke(this, exception);

    public Task WhenReleasedAsync() => Volatile.Read(ref _releaseTail);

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

    public ShellPageOptions? GetOptions(Page? page) =>
        page is not null && _owned.TryGetValue(page, out var owned) ? owned.Options : null;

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
        Action? onRemoved = null, bool removeOnSectionRemoval = false, ShellPageOptions? options = null)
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
            RemoveOnSectionRemoval: removeOnSectionRemoval, Options: options);
        if (guard is not null)
        {
            page.Navigating += guard.Handler;
            PageLeaveGuard.MoveAfterFactoryGuard(page);
        }

        Observe(section);
        return true;
    }

    private const string InvalidTransfer = "Reattaching a region requires an empty host and an idle stack without native modals.";

    internal void Transfer(NavigationPage previous, NavigationPage next)
    {
        if (previous.IsNavigating || next.IsNavigating || next.StackDepth != 0 ||
            previous.ModalStack.Count != 0 || next.ModalStack.Count != 0)
        {
            throw new InvalidOperationException(InvalidTransfer);
        }

        var history = previous.NavigationStack;
        if (_observedSections.Remove(previous))
        {
            previous.PageRemoved -= OnPageRemoved;
            previous.PropertyChanged -= OnSectionChanged;
        }

        if (history.Count == 0)
        {
            return;
        }

        try
        {
            // Remove hidden pages first so the old host never presents an intermediate page.
            foreach (var page in history)
            {
                var depth = previous.StackDepth;
                try
                {
                    previous.RemovePage(page);
                }
                catch (Exception error) when (previous.StackDepth == depth - 1)
                {
                    ReportFailure(error);
                }
            }

            next.Content = history[^1];
            for (var index = 0; index < history.Count - 1; index++)
            {
                var page = history[index];
                try
                {
                    next.InsertPage(page, history[^1]);
                }
                catch (Exception error) when (next.NavigationStack.Contains(page))
                {
                    ReportFailure(error);
                }
            }
        }
        finally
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
                if (saved.Find(page) is { } options)
                {
                    _owned[page] = _owned.TryGetValue(page, out var owned)
                        ? owned with { Options = options }
                        : new OwnedPage(item.Section, null, null, null, Options: options);
                    Observe(item.Section);
                }
            }
        }

        if (!detached.Any())
        {
            _detachedOptions = null;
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

    public void Discard(IAsyncDisposable? lifetime)
    {
        if (lifetime is not null)
        {
            var previous = Volatile.Read(ref _releaseTail);
            // Reserve the next link before invoking user code. A disposer may cause another page to close.
            var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            Volatile.Write(ref _releaseTail, completion.Task);
            _ = DisposeAsync(previous, lifetime, completion);
        }
    }

    private async Task DisposeAsync(Task previous, IAsyncDisposable lifetime, TaskCompletionSource completion)
    {
        try
        {
            await previous;
            await lifetime.DisposeAsync();
        }
        catch (Exception exception)
        {
            CleanupFailed?.Invoke(this, exception);
        }
        finally
        {
            completion.TrySetResult();
        }
    }

    private void OnPageRemoved(object? sender, PageRemovedEventArgs args) => Release(args.Page);

    private void OnSectionChanged(object? sender, AvaloniaPropertyChangedEventArgs args)
    {
        if (sender is not NavigationPage section)
        {
            return;
        }

        if (!section.IsNavigating &&
            (args.Property == NavigationPage.IsNavigatingProperty || args.Property == NavigationPage.ContentProperty))
        {
            foreach (var (page, _) in _owned.Where(entry => ReferenceEquals(entry.Value.Section, section) &&
                                                            !_removingStackPages.Contains(entry.Key) &&
                                                            (_pendingStackRemovals.Contains(entry.Key) ||
                                                             !section.NavigationStack.Contains(entry.Key) &&
                                                             !section.ModalStack.Contains(entry.Key))).ToArray())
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
                if (owned is { Options: { } options, Lifetime: null, OnRemoved: null } &&
                    section.NavigationStack.Contains(page))
                {
                    // An eager section can be reinserted with its native stack still intact.
                    (_detachedOptions ??= new()).GetValue(section, static owner => new DetachedPageOptions(owner))
                        .Remember(page, options);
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

        if (!_owned.Values.Any(entry => ReferenceEquals(entry.Section, owned.Section)))
        {
            owned.Section.PropertyChanged -= OnSectionChanged;
            owned.Section.PageRemoved -= OnPageRemoved;
            _observedSections.Remove(owned.Section);
        }

        if (owned.Options?.Key is { } key)
        {
            KeyReleased?.Invoke(page, key, transitionEnded);
        }

        Releasing?.Invoke(page);
        owned.Scope?.Close();
        owned.OnRemoved?.Invoke();
        Discard(owned.Lifetime);
        Discard(owned.Options?.Group?.Leave());
    }
}

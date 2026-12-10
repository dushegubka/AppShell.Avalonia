namespace AppShell.Avalonia.Navigation;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Overlays;

using global::Avalonia;
using global::Avalonia.Controls;

/// <summary>Tracks factory-owned resources against the actual native navigation stacks.</summary>
internal sealed class PageLifetimes
{
    private readonly Dictionary<Page, OwnedPage> _owned = new(ReferenceEqualityComparer.Instance);
    private readonly HashSet<ShellSection> _observedSections = new(ReferenceEqualityComparer.Instance);
    private readonly HashSet<Page> _pendingStackRemovals = new(ReferenceEqualityComparer.Instance);
    private readonly HashSet<Page> _removingStackPages = new(ReferenceEqualityComparer.Instance);
    private Task _releaseTail = Task.CompletedTask;

    public event EventHandler<Exception>? CleanupFailed;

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

    public Func<NavigatingFromEventArgs, Task>? FindGuard(Page page) =>
        _owned.TryGetValue(page, out var owned) ? owned.Guard : null;

    public bool IsTracked(Page page) => _owned.ContainsKey(page);

    public bool Owns(ShellPageScope scope, Page page) =>
        _owned.TryGetValue(page, out var owned) && ReferenceEquals(scope, owned.Scope);

    public ShellPageScope GetScope(ShellSection section, Page page, OverlayServices overlays)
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

    public bool Track(ShellSection section, Page page, ShellPageContent content, CancellationToken hostToken,
        Action? onRemoved = null, bool removeOnSectionRemoval = false)
    {
        if (content.Lifetime is null && content.CanLeaveAsync is null && onRemoved is null)
        {
            return false;
        }

        Func<NavigatingFromEventArgs, Task>? guard = null;
        if (content.CanLeaveAsync is { } canLeave)
        {
            guard = async args =>
            {
                try
                {
                    args.Cancel = !await canLeave(hostToken);
                }
                catch (OperationCanceledException) when (hostToken.IsCancellationRequested)
                {
                    args.Cancel = true;
                }
            };
        }

        _owned.Add(page, new OwnedPage(section, content.Lifetime, guard, onRemoved,
            RemoveOnSectionRemoval: removeOnSectionRemoval));
        if (guard is not null)
        {
            page.Navigating += guard;
            PageLeaveGuard.MoveAfterFactoryGuard(page);
        }

        Observe(section);
        return true;
    }

    private void Observe(ShellSection section)
    {
        if (_observedSections.Add(section))
        {
            section.PropertyChanged += OnSectionChanged;
            section.PageRemoved += OnPageRemoved;
        }
    }

    public void Reconcile(IReadOnlyList<ShellNavigationItem> items)
    {
        foreach (var section in _observedSections.ToArray())
        {
            if (!items.Any(item => ReferenceEquals(item.Section, section)))
            {
                ReleaseSection(section);
            }
        }
    }

    public void ReleaseAll()
    {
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
        if (sender is not ShellSection section)
        {
            return;
        }

        if (!section.IsNavigating &&
            (args.Property == NavigationPage.IsNavigatingProperty || args.Property == NavigationPage.ContentProperty))
        {
            foreach (var (page, _) in _owned.Where(entry => ReferenceEquals(entry.Value.Section, section) &&
                         !_removingStackPages.Contains(entry.Key) &&
                         (_pendingStackRemovals.Contains(entry.Key) ||
                          !section.NavigationStack.Contains(entry.Key) && !section.ModalStack.Contains(entry.Key))).ToArray())
            {
                if (_pendingStackRemovals.Remove(page))
                {
                    RemoveFromStackAndRelease(section, page);
                }
                else
                {
                    Release(page);
                }
            }
        }
    }

    private void ReleaseSection(ShellSection section)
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
            }
        }
    }

    private void RemoveFromStackAndRelease(ShellSection section, Page page)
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

    public void Release(Page page)
    {
        if (!_owned.Remove(page, out var owned))
        {
            return;
        }

        _pendingStackRemovals.Remove(page);
        if (owned.Guard is { } guard)
        {
            page.Navigating -= guard;
        }

        if (!_owned.Values.Any(entry => ReferenceEquals(entry.Section, owned.Section)))
        {
            owned.Section.PropertyChanged -= OnSectionChanged;
            owned.Section.PageRemoved -= OnPageRemoved;
            _observedSections.Remove(owned.Section);
        }

        owned.Scope?.Close();
        owned.OnRemoved?.Invoke();
        Discard(owned.Lifetime);
    }

    private sealed class ScopedPageLifetime : IAsyncDisposable
    {
        private readonly IAsyncDisposable _page;
        private readonly IAsyncDisposable _scope;

        public ScopedPageLifetime(IAsyncDisposable page, IAsyncDisposable scope)
        {
            _page = page;
            _scope = scope;
        }

        public async ValueTask DisposeAsync()
        {
            try
            {
                await _page.DisposeAsync();
            }
            finally
            {
                await _scope.DisposeAsync();
            }
        }
    }

    private sealed class SynchronousPageLifetime : IAsyncDisposable
    {
        private readonly IDisposable _page;

        public SynchronousPageLifetime(IDisposable page)
        {
            _page = page;
        }

        public ValueTask DisposeAsync()
        {
            _page.Dispose();
            return ValueTask.CompletedTask;
        }
    }

    private sealed record OwnedPage(ShellSection Section, IAsyncDisposable? Lifetime,
        Func<NavigatingFromEventArgs, Task>? Guard, Action? OnRemoved, ShellPageScope? Scope = null,
        bool RemoveOnSectionRemoval = false);
}

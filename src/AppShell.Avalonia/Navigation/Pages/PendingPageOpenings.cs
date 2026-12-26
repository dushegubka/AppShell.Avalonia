namespace AppShell.Avalonia.Navigation.Pages;

using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Session;

/// <summary>Reserves a key before dispatch, including synchronous re-entry from a factory or leave guard.</summary>
internal sealed class PendingPageOpenings
{
    private readonly Dictionary<PendingPageKey, Task> _pending = [];
    private readonly AsyncLocal<Task?> _executing = new();
    private long _nextVersion;
    private long _committedVersion;
    private List<long>? _waitingSelections;

    // Unqualified pushes resolve their section when dequeued. Separate them at selection boundaries.
    internal void BeginSelection()
    {
        lock (_pending)
        {
            _committedVersion = ++_nextVersion;
            _waitingSelections?.Clear();
        }
    }

    // Only contended selections need provisional versions. A canceled waiter can leave in any order.
    internal long QueueSelection()
    {
        lock (_pending)
        {
            (_waitingSelections ??= []).Add(++_nextVersion);
            return _nextVersion;
        }
    }

    internal void EndSelectionWait(long version, bool admitted)
    {
        lock (_pending)
        {
            var waiting = _waitingSelections!;
            var index = waiting.IndexOf(version);
            if (index < 0)
            {
                return;
            }

            if (admitted)
            {
                _committedVersion = version;
                waiting.RemoveRange(0, index + 1);
            }
            else
            {
                waiting.RemoveAt(index);
                CommitIfIdle();
            }
        }
    }

    // Once there are no owners or waiters, no key can still refer to a canceled selection.
    private void CommitIfIdle()
    {
        if (_pending.Count == 0 && _waitingSelections is not { Count: > 0 })
        {
            _committedVersion = _nextVersion;
        }
    }

    private Task? FindPending(PendingPageKey key)
    {
        if (_pending.TryGetValue(key, out var existing) || key.Section is not null ||
            key.SelectionVersion == _nextVersion)
        {
            return existing;
        }

        // The key uses the last live selection. Every newer version was canceled, but a push
        // queued behind it still owns its original key until it completes.
        foreach (var (candidate, task) in _pending)
        {
            if (candidate.SelectionVersion > key.SelectionVersion &&
                candidate with { SelectionVersion = key.SelectionVersion } == key)
            {
                return task;
            }
        }

        return null;
    }

    internal Task<T> RunAsync<T>(NavigationContext session, ShellPageRequest page, PageOperation operation,
        Func<Task<T>> start, Func<NavigationResult, Task<T>> skip, CancellationToken token)
    {
        // Only validated requests with a non-default duplicate policy reach the reservation.
        var options = page.Options!;
        var key = options.LinkRequestKey ?? options.Key!.Value;

        if (token.IsCancellationRequested)
        {
            return Task.FromCanceled<T>(token);
        }

        // A factory or guard cannot wait on work queued behind its own navigation.
        if (session.Navigator.IsBlockedByCallback ||
            options.DuplicatePolicy == ShellPageDuplicatePolicy.Join && _executing.Value is { IsCompleted: false })
        {
            return skip(session.Reject(NavigationResult.Rejected));
        }

        PendingPageKey identity;
        Task<T>? joined = null;
        TaskCompletionSource<T>? owner = null;
        lock (_pending)
        {
            var selection = _waitingSelections is { Count: > 0 } ? _waitingSelections[^1] : _committedVersion;
            identity = new PendingPageKey(key, options.Section, options.Section is null ? selection : 0,
                options.Group, page.Destination, typeof(T), operation, session.Attachment);
            if (FindPending(identity) is { } existing)
            {
                if (options.DuplicatePolicy == ShellPageDuplicatePolicy.Join)
                {
                    joined = (Task<T>)existing;
                }
            }
            else
            {
                owner = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
                _pending.Add(identity, owner.Task);
            }
        }

        if (joined is not null)
        {
            if (!WindowWait.TryBegin(session, out var wait))
            {
                return skip(session.Reject(NavigationResult.Rejected));
            }

            var pending = joined.WaitAsync(token);
            return wait is null ? pending : wait.UntilAsync(pending);
        }

        if (owner is null)
        {
            // User callbacks must never run under the reservation lock.
            return skip(options.DuplicatePolicy == ShellPageDuplicatePolicy.Ignore
                ? NavigationResult.Ignored
                : session.Reject(NavigationResult.Rejected));
        }

        _ = CompleteAsync(identity, owner, start);
        return owner.Task;
    }

    private async Task CompleteAsync<T>(PendingPageKey key, TaskCompletionSource<T> owner, Func<Task<T>> start)
    {
        try
        {
            T result;
            try
            {
                _executing.Value = owner.Task;
                result = await start().ConfigureAwait(false);
            }
            finally
            {
                _executing.Value = null;
                lock (_pending)
                {
                    _pending.Remove(key);
                    CommitIfIdle();
                }
            }

            owner.SetResult(result);
        }
        catch (OperationCanceledException exception)
        {
            owner.SetCanceled(exception.CancellationToken);
        }
        catch (Exception exception)
        {
            owner.SetException(exception);
        }
    }
}

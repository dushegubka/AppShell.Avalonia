namespace AppShell.Avalonia.Navigation.Pages;

using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Session;

/// <summary>Reserves a key before dispatch, including synchronous re-entry from a factory or leave guard.</summary>
internal sealed class PendingPageOpenings
{
    private const string MissingKey = "A page duplicate policy requires a key with a non-null value.";
    private readonly Dictionary<PendingPageKey, Task> _pending = [];
    private readonly AsyncLocal<Task?> _executing = new();
    private long _selectionVersion;

    // Unqualified pushes resolve their section when dequeued. Separate them at selection boundaries.
    internal void BeginSelection() => Interlocked.Increment(ref _selectionVersion);

    internal Task<T> RunAsync<T>(NavigationContext session, ShellPageRequest page, PageOperation operation,
        Func<Task<T>> start, Func<NavigationResult, T> skip, CancellationToken token)
    {
        if (page.Options is not { } options || (options.LinkRequestKey ?? options.Key) is not { Value: not null } key)
        {
            throw new ArgumentException(MissingKey, nameof(page));
        }

        if (!Enum.IsDefined(options.DuplicatePolicy))
        {
            throw new ArgumentOutOfRangeException(nameof(options.DuplicatePolicy));
        }

        if (token.IsCancellationRequested)
        {
            return Task.FromCanceled<T>(token);
        }

        // A factory or guard cannot wait on work queued behind its own navigation.
        if (session.Navigator.IsBlockedByCallback ||
            options.DuplicatePolicy == ShellPageDuplicatePolicy.Join && _executing.Value is { IsCompleted: false })
        {
            return Task.FromResult(skip(session.Reject(NavigationResult.Rejected)));
        }

        var selection = options.Section is null ? Volatile.Read(ref _selectionVersion) : 0;
        var identity = new PendingPageKey(key, options.Section, selection, options.Group, page.RegisteredPageType,
            typeof(T), operation, session.Attachment);
        TaskCompletionSource<T>? owner = null;
        lock (_pending)
        {
            if (_pending.TryGetValue(identity, out var existing))
            {
                if (options.DuplicatePolicy == ShellPageDuplicatePolicy.Join)
                {
                    return ((Task<T>)existing).WaitAsync(token);
                }
            }
            else
            {
                owner = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
                _pending.Add(identity, owner.Task);
            }
        }

        if (owner is null)
        {
            // User callbacks must never run under the reservation lock.
            return Task.FromResult(skip(options.DuplicatePolicy == ShellPageDuplicatePolicy.Ignore
                ? NavigationResult.Completed
                : session.Reject(NavigationResult.Rejected)));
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

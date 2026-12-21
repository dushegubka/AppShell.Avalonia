namespace AppShell.Avalonia.Navigation.Lifetimes;

using Session;

/// <summary>Serialize related cleanup while allowing independent stacks to drain concurrently.</summary>
internal sealed class PageReleaseQueue
{
    private const int MaxConcurrentReleases = 4;
    private const int ReleaseBacklogLimit = 64;
    private int _unfinished;
    private readonly Dictionary<object, Task> _tails = new(ReferenceEqualityComparer.Instance);
    private readonly SemaphoreSlim _slots = new(MaxConcurrentReleases);
    private readonly NavigationContext _owner;

    // Stop creating new resources at the high-water mark. Back and shutdown must always drain.
    internal bool IsFull => Volatile.Read(ref _unfinished) >= ReleaseBacklogLimit;

    internal PageReleaseQueue(NavigationContext owner)
    {
        _owner = owner;
    }

    internal Task WhenReleasedAsync()
    {
        lock (_tails)
        {
            return _tails.Count switch
            {
                0 => Task.CompletedTask,
                1 => _tails.Values.First(),
                _ => Task.WhenAll(_tails.Values)
            };
        }
    }

    internal void Enqueue(object key, IAsyncDisposable lifetime)
    {
        // Reserve before invoking application code. A disposer may close another page.
        var done = new PageRelease();
        Task previous;
        lock (_tails)
        {
            previous = _tails.GetValueOrDefault(key, Task.CompletedTask);
            _tails[key] = done.Task;
            _unfinished++;
        }

        _ = ReleaseAsync(key, lifetime, previous, done);
    }

    private async Task ReleaseAsync(object key, IAsyncDisposable lifetime, Task previous, PageRelease done)
    {
        await previous;
        await _slots.WaitAsync();
        try
        {
            done.Enter(_owner);
            await lifetime.DisposeAsync();
        }
        catch (Exception exception)
        {
            _owner.Pages.ReportFailure(exception);
        }
        finally
        {
            _slots.Release();
            lock (_tails)
            {
                if (ReferenceEquals(_tails[key], done.Task))
                {
                    _tails.Remove(key);
                }

                _unfinished--;
                done.Complete();
            }
        }
    }
}

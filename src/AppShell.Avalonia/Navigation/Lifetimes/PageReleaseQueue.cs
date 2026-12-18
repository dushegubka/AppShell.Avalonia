namespace AppShell.Avalonia.Navigation.Lifetimes;

/// <summary>Serialize related cleanup while allowing independent stacks to drain concurrently.</summary>
internal sealed class PageReleaseQueue
{
    private const int MaxConcurrentReleases = 4;
    private readonly Dictionary<object, Task> _tails = new(ReferenceEqualityComparer.Instance);
    private readonly SemaphoreSlim _slots = new(MaxConcurrentReleases);
    private readonly PageLifetimes _owner;

    internal PageReleaseQueue(PageLifetimes owner)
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
        var done = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        Task previous;
        lock (_tails)
        {
            previous = _tails.GetValueOrDefault(key, Task.CompletedTask);
            _tails[key] = done.Task;
        }

        _ = ReleaseAsync(key, lifetime, previous, done);
    }

    private async Task ReleaseAsync(object key, IAsyncDisposable lifetime, Task previous, TaskCompletionSource done)
    {
        await previous;
        await _slots.WaitAsync();
        try
        {
            await lifetime.DisposeAsync();
        }
        catch (Exception exception)
        {
            _owner.ReportFailure(exception);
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

                done.SetResult();
            }
        }
    }
}

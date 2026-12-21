namespace AppShell.Avalonia.Navigation.Events.Delivery;

using System.Diagnostics;
using Lifecycle;
using Session;
using global::Avalonia.Threading;

/// <summary>One bounded mailbox per subscriber. No user handler runs under the lock or in OnNext.</summary>
internal sealed class AsyncEventSubscription<TEvent> : IAsyncEventSubscription, IObserver<TEvent>
    where TEvent : ShellNavigationEvent
{
    private readonly Lock _gate = new();
    private readonly Queue<TEvent> _queue = [];
    private readonly EventConcurrency _mode;
    private readonly EventExecution _execution;
    private ShellLifecycle? _lifecycle;
    private NavigationContext? _owner;
    private readonly int _limit;
    private readonly int _capacity;
    private readonly TaskCompletionSource _completion = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private Func<TEvent, CancellationToken, Task>? _handler;
    private Action<Exception>? _onError;
    private IDisposable? _subscription;
    private readonly List<EventRun> _active = [];
    private bool _closed;
    private readonly NavigationSubscriptionStatistics? _statistics;
    private long _dropped;

    internal AsyncEventSubscription(Func<TEvent, CancellationToken, Task> handler, EventConcurrency concurrency,
        EventExecution execution, int maxConcurrency, int queueCapacity, Action<Exception>? onError,
        ShellLifecycle? lifecycle, NavigationSubscriptionStatistics? statistics)
    {
        ArgumentNullException.ThrowIfNull(handler);
        if (!Enum.IsDefined(concurrency))
        {
            throw new ArgumentOutOfRangeException(nameof(concurrency));
        }

        if (!Enum.IsDefined(execution))
        {
            throw new ArgumentOutOfRangeException(nameof(execution));
        }

        ArgumentOutOfRangeException.ThrowIfLessThan(maxConcurrency, 1);
        ArgumentOutOfRangeException.ThrowIfNegative(queueCapacity);
        _handler = handler;
        _mode = concurrency;
        _execution = execution;
        _lifecycle = lifecycle;
        _statistics = statistics;
        _limit = concurrency == EventConcurrency.Parallel ? maxConcurrency : 1;
        _capacity = concurrency == EventConcurrency.SkipWhileBusy ? 0 : queueCapacity;
        _onError = onError;
    }

    public long DroppedCount => _statistics?.DroppedCount ?? Interlocked.Read(ref _dropped);
    internal Task Completion => _completion.Task;

    internal void Connect(INavigationEvents events)
    {
        _owner = (events as NavigationEventSource)?.Owner;
        var subscription = events.Observe<TEvent>().Subscribe(this);
        lock (_gate)
        {
            if (!_closed)
            {
                _subscription = subscription;
                return;
            }
        }

        subscription.Dispose();
    }

    public void OnNext(TEvent value)
    {
        lock (_gate)
        {
            if (_closed)
            {
                return;
            }

            if (_mode == EventConcurrency.Latest)
            {
                if (_queue.Count != 0)
                {
                    _queue.Dequeue();
                    _queue.Enqueue(value);
                    RecordDrop();
                    return;
                }

                if (_active.Count > 0)
                {
                    _active[0].RequestCancellation();
                }
            }
            else if (_queue.Count - (_limit - _active.Count) >= _capacity)
            {
                RecordDrop();
                return;
            }

            _queue.Enqueue(value);
            if (_active.Count + _queue.Count <= _limit)
            {
                Schedule();
            }
        }
    }

    private void RecordDrop()
    {
        if (_statistics is null)
        {
            _dropped++;
        }
        else
        {
            _statistics.RecordDrop();
        }
    }

    private void Schedule()
    {
        // The publisher's AsyncLocal navigation reservation must not make a new request look reentrant.
        if (_execution == EventExecution.UI)
        {
            using var flow = ExecutionContext.IsFlowSuppressed() ? default : ExecutionContext.SuppressFlow();
            Dispatcher.UIThread.Post(Start, DispatcherPriority.Background);
        }
        else
        {
            ThreadPool.UnsafeQueueUserWorkItem(static owner => owner.Start(), this, preferLocal: false);
        }
    }

    private void Start() => _ = RunAsync();

    private async Task RunAsync()
    {
        TEvent value;
        EventRun run;
        Func<TEvent, CancellationToken, Task> handler;
        lock (_gate)
        {
            if (_closed)
            {
                return;
            }

            value = _queue.Dequeue();
            handler = _handler!;
            run = new EventRun(Completion, _lifecycle, _owner);
            _active.Add(run);
        }

        using var context = run.Enter();
        var token = run.Token;
        try
        {
            if (token.IsCancellationRequested)
            {
                lock (_gate)
                {
                    if (!_closed)
                    {
                        RecordDrop();
                    }
                }

                return;
            }

            await handler(value, token).ConfigureAwait(_execution == EventExecution.UI);
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
        }
        catch (Exception error)
        {
            await ReportAsync(error).ConfigureAwait(false);
        }
        finally
        {
            await FinishRunAsync(run).ConfigureAwait(false);
        }
    }

    private async Task FinishRunAsync(EventRun run)
    {
        Task? cancellation;
        lock (_gate)
        {
            cancellation = run.Cancellation;
            if (cancellation is null)
            {
                ReleaseWorker(run);
                return;
            }
        }

        try
        {
            await cancellation.ConfigureAwait(false);
        }
        catch (Exception error)
        {
            await ReportAsync(error).ConfigureAwait(false);
        }
        finally
        {
            lock (_gate)
            {
                ReleaseWorker(run);
            }
        }
    }

    private void ReleaseWorker(EventRun run)
    {
        _active.Remove(run);
        if (_closed && _active.Count == 0)
        {
            Complete();
        }
        else if (!_closed && _active.Count + _queue.Count >= _limit)
        {
            Schedule();
        }
    }

    private void Complete()
    {
        _onError = null;
        _lifecycle = null;
        _owner = null;
        _completion.TrySetResult();
    }

    private async Task ReportAsync(Exception error)
    {
        if ((_execution == EventExecution.UI || _lifecycle is not null) && !Dispatcher.UIThread.CheckAccess())
        {
            await Dispatcher.UIThread.InvokeAsync(() => Report(error));
        }
        else
        {
            Report(error);
        }
    }

    private void Report(Exception error)
    {
        try
        {
            if (_onError is { } report)
            {
                report(error);
            }
            else
            {
                Trace.TraceError(error.ToString());
            }
        }
        catch (Exception callbackError)
        {
            Trace.TraceError(callbackError.ToString());
        }
    }

    public void OnCompleted() => Dispose();

    public void OnError(Exception error)
    {
        Report(error);
        Dispose();
    }

    public void Dispose()
    {
        IDisposable? subscription;
        lock (_gate)
        {
            if (_closed)
            {
                return;
            }

            _closed = true;
            subscription = _subscription;
            _subscription = null;
            _handler = null;
            _queue.Clear();
            if (_active.Count == 0)
            {
                Complete();
            }
            else
            {
                foreach (var run in _active)
                {
                    run.RequestCancellation();
                }
            }
        }

        subscription?.Dispose();
    }

    public ValueTask DisposeAsync()
    {
        Dispose();
        return ReferenceEquals(EventRun.CurrentSubscription, Completion)
            ? ValueTask.CompletedTask
            : new ValueTask(Completion);
    }
}

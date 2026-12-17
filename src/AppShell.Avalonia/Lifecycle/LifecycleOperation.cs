namespace AppShell.Avalonia.Lifecycle;

using System.ComponentModel;
using System.Windows.Input;
using Execution;
using global::Avalonia.Threading;

/// <summary>Configure before registration. One operation can have only one owner.</summary>
public sealed class LifecycleOperation : INotifyPropertyChanged
{
    private const string AlreadyRegistered = "Configure an operation before adding it to a single lifecycle.";
    private const string NotAttached = "The operation must be attached to a page or section first.";
    private readonly Func<CancellationToken, Task> _callback;
    private readonly bool _once;
    private LifecyclePolicy _policy;
    private Action<Exception>? _onError;
    private TimeSpan _delay;
    private ShellLifecycle? _owner;
    private OperationRunner? _runner;
    private OperationSubscriptions? _signals;
    private LifecycleCommand? _cancel;
    private LifecycleCommand? _retry;
    private LifecycleCommand? _restart;
    private TaskCompletionSource? _completion;

    private LifecycleOperation(Func<CancellationToken, Task> callback, bool once, LifecyclePolicy policy)
    {
        ArgumentNullException.ThrowIfNull(callback);
        _callback = callback;
        _once = once;
        _policy = policy;
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    public LifecycleOperationState State { get; private set; }
    public Exception? Error { get; private set; }
    public bool IsRunning => State is LifecycleOperationState.Running or LifecycleOperationState.Canceling;
    public bool HasError => State == LifecycleOperationState.Failed;
    public bool IsCompleted => State == LifecycleOperationState.Completed;
    public bool IsCanceled => State == LifecycleOperationState.Canceled;

    public ICommand CancelCommand =>
        _cancel ??= new LifecycleCommand(() => State == LifecycleOperationState.Running, Cancel);

    public ICommand RetryCommand => _retry ??= new LifecycleCommand(() => HasError && CanStart, Restart);
    public ICommand RestartCommand => _restart ??= new LifecycleCommand(() => CanStart, Restart);

    private bool CanStart => _runner?.Allowed == true && _owner?.IsRemoved == false;
    internal bool IsAttached => _runner is not null;
    internal bool OnceOnly => _once;

    /// <summary>Start on first use, continue until removal. A successful attempt survives reactivation.</summary>
    public static LifecycleOperation Once(Func<CancellationToken, Task> operation) =>
        new(operation, true, LifecyclePolicies.UntilRemoved);

    /// <summary>Run once per period in which the policy holds. Defaults to WhileActive.</summary>
    public static LifecycleOperation Create(Func<CancellationToken, Task> operation) => WhileActive(operation);

    public static LifecycleOperation WhileActive(Func<CancellationToken, Task> operation) =>
        new(operation, false, LifecyclePolicies.WhileActive);

    /// <summary>Prepare a managed operation while the page is current. Assign the returned operation
    /// to its property before calling ShellLifecycle.Add, which can start it synchronously.</summary>
    public static LifecycleOperation WhileCurrent(Func<CancellationToken, Task> operation) =>
        new(operation, false, LifecyclePolicies.WhileCurrent);

    /// <summary>Replace the eligibility predicate, including the default. Combine conditions in one predicate.
    /// Leaving the policy cancels the running attempt.</summary>
    public LifecycleOperation While(LifecyclePolicy policy)
    {
        CheckConfiguration();
        ArgumentNullException.ThrowIfNull(policy);
        _policy = policy;
        return this;
    }

    public LifecycleOperation OnError(Action<Exception> handler)
    {
        CheckConfiguration();
        ArgumentNullException.ThrowIfNull(handler);
        _onError = handler;
        return this;
    }

    /// <summary>Delay each attempt, including the first. A newer request cancels the delay.</summary>
    public LifecycleOperation Debounce(TimeSpan delay)
    {
        CheckConfiguration();
        ArgumentOutOfRangeException.ThrowIfLessThan(delay, TimeSpan.Zero);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(delay.TotalMilliseconds, uint.MaxValue - 1d);
        _delay = delay;
        return this;
    }

    /// <summary>Restart on matching notifications. An empty filter matches every property.</summary>
    public LifecycleOperation RestartOn(INotifyPropertyChanged source, params string[] properties) =>
        Observe(source, properties, true);

    /// <summary>Check the policy without restarting work if eligibility remains unchanged.</summary>
    public LifecycleOperation ReevaluateOn(INotifyPropertyChanged source, params string[] properties) =>
        Observe(source, properties, false);

    public LifecycleOperation RestartOn<T>(IObservable<T> source)
    {
        CheckConfiguration();
        ArgumentNullException.ThrowIfNull(source);
        (_signals ??= new OperationSubscriptions()).Add(source);
        return this;
    }

    private LifecycleOperation Observe(INotifyPropertyChanged source, string[] properties, bool restart)
    {
        CheckConfiguration();
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(properties);
        (_signals ??= new OperationSubscriptions()).Add(source, properties, restart);
        return this;
    }

    private void CheckConfiguration()
    {
        if (_owner is not null)
        {
            throw new InvalidOperationException(AlreadyRegistered);
        }
    }

    internal void Register(ShellLifecycle owner)
    {
        CheckConfiguration();
        _owner = owner;
    }

    internal void Attach(TimeProvider clock)
    {
        _runner = new OperationRunner(this, _owner!, _policy, _signals, clock);
        _runner.Start();
    }

    internal void Reevaluate() => _runner?.Evaluate();
    internal Task WhenStopped() => _runner?.WhenStopped() ?? Task.CompletedTask;

    internal async Task InvokeAsync(TimeProvider clock, CancellationToken token)
    {
        if (_delay > TimeSpan.Zero)
        {
            await Task.Delay(_delay, clock, token);
        }

        token.ThrowIfCancellationRequested();
        await _callback(token);
    }

    /// <summary>Pause automatic launches until an explicit restart.</summary>
    public void Cancel() => Runner.Pause();

    /// <summary>Wait for the latest requested run. A closed policy defers the run until it opens.</summary>
    public Task RestartAsync()
    {
        Restart();
        return WaitAsync();
    }

    /// <summary>Retry a failed operation if allowed, otherwise wait for or return the current outcome.</summary>
    public Task RetryAsync()
    {
        if (HasError && CanStart)
        {
            Restart();
        }

        return WaitAsync();
    }

    private void Restart() => Runner.Restart();

    private OperationRunner Runner
    {
        get
        {
            Dispatcher.UIThread.VerifyAccess();
            ObjectDisposedException.ThrowIf(_owner?.IsRemoved == true, this);
            return _runner ?? throw new InvalidOperationException(NotAttached);
        }
    }

    /// <summary>Wait for this attempt. Canceling the wait leaves the operation running.</summary>
    public Task WaitAsync(CancellationToken cancellationToken = default)
    {
        Dispatcher.UIThread.VerifyAccess();
        var completion = State switch
        {
            LifecycleOperationState.Completed => Task.CompletedTask,
            LifecycleOperationState.Failed => Task.FromException(Error!),
            LifecycleOperationState.Canceled => Task.FromCanceled(new CancellationToken(true)),
            _ => (_completion ??= new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously)).Task
        };
        return completion.WaitAsync(cancellationToken);
    }

    internal void Transition(LifecycleOperationState state, Exception? error = null)
    {
        State = state;
        Error = error;
        if (_completion is { } completion && (IsCompleted || IsCanceled || HasError))
        {
            _completion = null;
            if (error is not null)
            {
                completion.TrySetException(error);
                _ = completion.Task.Exception;
            }
            else if (IsCanceled)
            {
                completion.TrySetCanceled();
            }
            else
            {
                completion.TrySetResult();
            }
        }

        try
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(null));
        }
        catch (Exception exception)
        {
            _owner!.ReportError(exception);
        }

        RefreshCommands();
        if (error is not null)
        {
            _owner!.ReportError(error, _onError);
        }
    }

    internal void RefreshCommands()
    {
        try
        {
            _cancel?.Refresh();
            _retry?.Refresh();
            _restart?.Refresh();
        }
        catch (Exception exception)
        {
            _owner!.ReportError(exception);
        }
    }
}

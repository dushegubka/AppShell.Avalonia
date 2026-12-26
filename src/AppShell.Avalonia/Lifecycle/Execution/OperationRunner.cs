namespace AppShell.Avalonia.Lifecycle.Execution;

/// <summary>Serializes callbacks on the owner's UI dispatcher. Only the latest pending run is retained.</summary>
internal sealed class OperationRunner
{
    private readonly LifecycleOperation _operation;
    private readonly ShellLifecycle _owner;
    private readonly LifecyclePolicy _policy;
    private readonly OperationSubscriptions? _signals;
    private readonly TimeProvider _clock;
    private CancellationTokenSource? _active;
    private TaskCompletionSource? _drain;
    private bool _requested;
    private bool _paused;
    private bool _pumping;
    private bool _ready;
    private Exception? _signalError;

    internal OperationRunner(LifecycleOperation operation, ShellLifecycle owner, LifecyclePolicy policy,
        OperationSubscriptions? signals, TimeProvider clock)
    {
        _operation = operation;
        _owner = owner;
        _policy = policy;
        _signals = signals;
        _clock = clock;
    }

    internal bool Allowed { get; private set; }

    internal void Start()
    {
        Connect();
        Evaluate();
    }

    private bool Connect()
    {
        try
        {
            _signals?.Connect(this);
            _ready = true;
            return true;
        }
        catch (Exception error)
        {
            try
            {
                _signals?.Dispose();
            }
            catch (Exception cleanupError)
            {
                error = new AggregateException(error, cleanupError);
            }

            Fail(error);
            return false;
        }
    }

    internal void Evaluate(bool restart = false)
    {
        if (_owner.IsRemoved)
        {
            Allowed = false;
            _requested = false;
            try
            {
                _signals?.Dispose();
            }
            catch (Exception error)
            {
                _owner.ReportError(error);
            }

            Stop();
            _operation.RefreshCommands();
            return;
        }

        bool allowed;
        try
        {
            allowed = _policy(_owner.State);
        }
        catch (Exception error)
        {
            Allowed = false;
            Fail(error);
            return;
        }

        if (!restart && allowed == Allowed)
        {
            return;
        }

        Allowed = allowed;
        if (!allowed)
        {
            _requested = restart;
            if (!restart || _active is not null)
            {
                Stop();
            }

            // Repeated requests behind a closed policy share the same pending completion.
            if (restart && _operation.State != LifecycleOperationState.Pending)
            {
                _operation.Transition(LifecycleOperationState.Pending);
            }
        }
        else if (restart || !_paused && !_operation.HasError && (!_operation.OnceOnly || !_operation.IsCompleted))
        {
            Request();
        }

        _operation.RefreshCommands();
    }

    internal void Signal(bool restart)
    {
        if (!_ready || _owner.IsRemoved)
        {
            return;
        }

        if (restart && !_paused)
        {
            Restart();
        }
        else
        {
            Evaluate();
        }
    }

    internal void Restart()
    {
        _paused = false;
        _signalError = null;
        if (_ready || Connect())
        {
            Evaluate(restart: true);
        }
    }

    internal void Pause()
    {
        _paused = true;
        _requested = false;
        Stop();
    }

    internal void Fail(Exception error)
    {
        if (_owner.IsRemoved)
        {
            return;
        }

        _requested = false;
        if (_active is null)
        {
            _operation.Transition(LifecycleOperationState.Failed, error);
            return;
        }

        _signalError = error;
        Stop();
    }

    private void Stop()
    {
        if (_active is { } source)
        {
            if (source.IsCancellationRequested || _operation.State == LifecycleOperationState.Canceling)
            {
                return;
            }

            _operation.Transition(LifecycleOperationState.Canceling);
            try
            {
                source.Cancel();
            }
            catch (AggregateException error)
            {
                _owner.ReportError(error);
            }
        }
        else if (_operation.State == LifecycleOperationState.Pending)
        {
            _operation.Transition(LifecycleOperationState.Canceled);
        }
    }

    private void Request()
    {
        _requested = true;
        if (_active is not null)
        {
            Stop();
        }
        else if (!_pumping)
        {
            _ = PumpAsync();
        }
        else if (_operation.State != LifecycleOperationState.Pending)
        {
            // A retry from a completion/error handler must wait for the next run.
            _operation.Transition(LifecycleOperationState.Pending);
        }
    }

    private async Task PumpAsync()
    {
        _pumping = true;
        try
        {
            while (_requested && Allowed && !_owner.IsRemoved)
            {
                _requested = false;
                using var source = new CancellationTokenSource();
                _active = source;
                _operation.Transition(LifecycleOperationState.Running);
                Exception? failure = null;
                try
                {
                    using var execution = new LifecycleExecution(_owner);
                    await _operation.InvokeAsync(_clock, source.Token);
                }
                catch (OperationCanceledException) when (source.IsCancellationRequested)
                {
                    // A queued restart must not complete the wait for the replacement run.
                }
                catch (Exception error)
                {
                    failure = error;
                }

                _active = null;
                if (_signalError is { } signalError)
                {
                    _signalError = null;
                    _operation.Transition(LifecycleOperationState.Failed, signalError);
                }
                else if (source.IsCancellationRequested)
                {
                    if (failure is not null)
                    {
                        _owner.ReportError(failure);
                    }

                    if (!_requested)
                    {
                        _operation.Transition(LifecycleOperationState.Canceled);
                    }
                }
                else if (failure is not null)
                {
                    _operation.Transition(LifecycleOperationState.Failed, failure);
                }
                else
                {
                    _operation.Transition(LifecycleOperationState.Completed);
                }
            }
        }
        finally
        {
            _pumping = false;
            _drain?.TrySetResult();
        }
    }

    internal Task WhenStopped() => _pumping
        ? (_drain ??= new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously)).Task
        : Task.CompletedTask;
}

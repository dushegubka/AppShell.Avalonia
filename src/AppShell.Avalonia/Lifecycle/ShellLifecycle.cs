namespace AppShell.Avalonia.Lifecycle;

using global::AppShell.Avalonia.Notifications;
using global::AppShell.Avalonia.Navigation.Session;
using System.ComponentModel;
using global::Avalonia.Threading;

/// <summary>Owns independent operations for one page or section. Register on the UI thread.</summary>
/// <remarks>Once, WhileActive, WhileCurrent and Run register operations without returning a handle.
/// For progress, retry or cancellation, assign the handle before Add. An active owner may start it immediately.</remarks>
/// <example><code>
/// Load = LifecycleOperation.WhileActive(LoadAsync);
/// lifecycle.Add(Load);
/// await Load.WaitAsync(cancellationToken);
/// </code></example>
public sealed class ShellLifecycle : INotifyPropertyChanged
{
    private const string AlreadyBound = "A ShellLifecycle can only be bound to one owner.";
    private readonly List<LifecycleOperation> _operations = [];
    private bool _bound;
    internal NavigationContext? RegionContext { get; set; }
    internal bool IsDraining { get; set; }
    internal CancellationToken WindowLifetime { get; set; }
    internal CancellationToken StackLifetime { get; set; }
    private TimeProvider _clock = TimeProvider.System;

    public event PropertyChangedEventHandler? PropertyChanged;
    public event EventHandler<Exception>? Failed;

    internal void ReportError(Exception error, Action<Exception>? handler = null)
    {
        try
        {
            handler?.Invoke(error);
        }
        catch (Exception callbackError)
        {
            ObserverDelivery.Report(callbackError);
        }

        foreach (var subscriber in Delegate.EnumerateInvocationList(Failed))
        {
            try
            {
                subscriber(this, error);
            }
            catch (Exception callbackError)
            {
                ObserverDelivery.Report(callbackError);
            }
        }
    }

    public LifecycleState State { get; private set; }
    public bool IsActive => State.IsActive;
    public bool IsCurrent => State.IsCurrent;
    public bool IsRemoved => State.IsRemoved;

    /// <summary>Register one run without a handle. Use <see cref="Add"/> to retain control.</summary>
    public void Once(Func<CancellationToken, Task> operation) => Add(LifecycleOperation.Once(operation));

    /// <summary>Register an operation for each active interval without a handle. Use <see cref="Add"/> to retain control.</summary>
    public void WhileActive(Func<CancellationToken, Task> operation) => Add(LifecycleOperation.WhileActive(operation));

    /// <summary>Register an operation for each current interval without a handle. Use <see cref="Add"/> to retain control.</summary>
    public void WhileCurrent(Func<CancellationToken, Task> operation) =>
        Add(LifecycleOperation.WhileCurrent(operation));

    /// <summary>Register a policy-controlled operation without a handle. Use <see cref="Add"/> to retain control.</summary>
    public void Run(Func<CancellationToken, Task> operation, LifecyclePolicy policy) =>
        Add(LifecycleOperation.Create(operation).While(policy));

    /// <summary>An eligible operation may start synchronously here. Assign the handle before calling Add.</summary>
    public void Add(LifecycleOperation operation)
    {
        ArgumentNullException.ThrowIfNull(operation);
        ObjectDisposedException.ThrowIf(IsRemoved, this);
        if (_bound)
        {
            Dispatcher.UIThread.VerifyAccess();
        }

        operation.Register(this);
        _operations.Add(operation);
        if (_bound)
        {
            operation.Attach(_clock);
        }
    }

    internal void Bind(TimeProvider clock)
    {
        if (_bound)
        {
            throw new InvalidOperationException(AlreadyBound);
        }

        _clock = clock;
        _bound = true;
    }

    internal void Update(LifecycleState value)
    {
        if (State == value || IsRemoved)
        {
            return;
        }

        var old = State;
        State = value;
        var count = _operations.Count;
        for (var index = 0; index < count; index++)
        {
            var operation = _operations[index];
            if (operation.IsAttached)
            {
                operation.Reevaluate();
            }
            else if (!IsRemoved)
            {
                operation.Attach(_clock);
            }
            else
            {
                // An earlier callback can remove the owner before this operation gets a runner.
                operation.Transition(LifecycleOperationState.Canceled);
            }
        }

        Notify(nameof(State));
        if (old.IsActive != IsActive)
        {
            Notify(nameof(IsActive));
        }

        if (old.IsCurrent != IsCurrent)
        {
            Notify(nameof(IsCurrent));
        }

        if (IsRemoved)
        {
            Notify(nameof(IsRemoved));
        }
    }

    internal Task Remove()
    {
        Update(new LifecycleState { IsRemoved = true });
        return Task.WhenAll(_operations.Select(static operation => operation.WhenStopped()));
    }

    private void Notify(string name) => Notify(PropertyChanged, this, name);

    internal void Notify(PropertyChangedEventHandler? observers, object sender, string? name)
    {
        if (observers is null)
        {
            return;
        }

        var args = new PropertyChangedEventArgs(name);
        foreach (var observer in Delegate.EnumerateInvocationList(observers))
        {
            try
            {
                observer(sender, args);
            }
            catch (Exception error)
            {
                ReportError(error);
            }
        }
    }
}

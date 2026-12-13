namespace AppShell.Avalonia.Lifecycle.Execution;

using global::Avalonia.Threading;

internal sealed class RestartObserver<T> : IObserver<T>
{
    private readonly OperationRunner _runner;
    private readonly OperationSubscriptions _subscriptions;

    internal RestartObserver(OperationRunner runner, OperationSubscriptions subscriptions)
    {
        _runner = runner;
        _subscriptions = subscriptions;
    }

    public void OnNext(T value) => _subscriptions.Dispatch(_runner, true);

    public void OnError(Exception error)
    {
        if (Dispatcher.UIThread.CheckAccess())
        {
            _runner.Fail(error);
        }
        else
        {
            Dispatcher.UIThread.Post(() => _runner.Fail(error));
        }
    }

    public void OnCompleted()
    {
    }
}

namespace AppShell.Avalonia.Tests.Lifecycle.Support;

internal sealed class LifecycleStream : IObservable<int>, IDisposable
{
    private IObserver<int>? _observer;

    public bool Subscribed => _observer is not null;
    public bool ThrowOnDispose { get; init; }

    public IDisposable Subscribe(IObserver<int> observer)
    {
        _observer = observer;
        return this;
    }

    public void Emit() => _observer?.OnNext(1);

    public void Dispose()
    {
        _observer = null;
        if (ThrowOnDispose)
        {
            throw new InvalidOperationException();
        }
    }
}

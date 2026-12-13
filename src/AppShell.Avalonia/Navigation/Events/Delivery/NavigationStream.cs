namespace AppShell.Avalonia.Navigation.Events.Delivery;

internal sealed class NavigationStream<TEvent> : IObservable<TEvent> where TEvent : ShellNavigationEvent
{
    private readonly NavigationEventSource _owner;

    internal NavigationStream(NavigationEventSource owner)
    {
        _owner = owner;
    }

    public IDisposable Subscribe(IObserver<TEvent> observer)
    {
        ArgumentNullException.ThrowIfNull(observer);
        return _owner.Add<TEvent>(observer.OnNext, observer.OnCompleted);
    }
}

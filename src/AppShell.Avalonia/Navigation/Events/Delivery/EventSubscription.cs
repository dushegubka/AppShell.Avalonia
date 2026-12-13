namespace AppShell.Avalonia.Navigation.Events.Delivery;

/// <summary>Release callbacks even when the caller keeps the subscription token.</summary>
internal sealed class EventSubscription : IDisposable
{
    private NavigationEventSource? _owner;
    private Action<ShellNavigationEvent>? _handler;
    private Action? _completed;
    private readonly Type _type;

    internal EventSubscription(NavigationEventSource owner, Type type,
        Action<ShellNavigationEvent> handler, Action? completed)
    {
        _owner = owner;
        _type = type;
        _handler = handler;
        _completed = completed;
    }

    internal bool Accepts(Type type) => _type == type || _type == typeof(ShellNavigationEvent);

    internal void Deliver(ShellNavigationEvent value)
    {
        if (Accepts(value.GetType()))
        {
            _handler?.Invoke(value);
        }
    }

    internal void Complete()
    {
        if (Interlocked.Exchange(ref _owner, null) is null)
        {
            return;
        }

        _handler = null;
        Interlocked.Exchange(ref _completed, null)?.Invoke();
    }

    public void Dispose()
    {
        var owner = Interlocked.Exchange(ref _owner, null);
        _handler = null;
        _completed = null;
        owner?.Remove(this);
    }
}

namespace AppShell.Avalonia.Navigation.Events;

/// <summary>Notifications scoped to a single shell. Delivery is synchronous on the UI thread.</summary>
public interface INavigationEvents
{
    IDisposable Subscribe<TEvent>(Action<TEvent> handler) where TEvent : ShellNavigationEvent;
    IObservable<TEvent> Observe<TEvent>() where TEvent : ShellNavigationEvent;
}

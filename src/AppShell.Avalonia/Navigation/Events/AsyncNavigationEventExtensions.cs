namespace AppShell.Avalonia.Navigation.Events;

using Delivery;
using Lifecycle;

public static class AsyncNavigationEventExtensions
{
    extension(INavigationEvents events)
    {
        /// <summary>Register synchronously. The callback never executes inline with navigation.
        /// Sequential and Parallel refuse new arrivals when all slots and the bounded queue are full.</summary>
        public IAsyncEventSubscription SubscribeAsync<TEvent>(
            Func<TEvent, CancellationToken, Task> handler,
            EventConcurrency concurrency,
            EventExecution execution,
            int queueCapacity = 32,
            int maxConcurrency = 4,
            Action<Exception>? onError = null) where TEvent : ShellNavigationEvent
        {
            ArgumentNullException.ThrowIfNull(events);
            return Register(events, handler, concurrency, execution, queueCapacity, maxConcurrency, onError, null);
        }
    }

    extension(ShellLifecycle lifecycle)
    {
        /// <summary>Subscribe while eligible. Cancellation drains running work before releasing the page scope.</summary>
        public void SubscribeAsync<TEvent>(
            INavigationEvents events,
            Func<TEvent, CancellationToken, Task> handler,
            EventConcurrency concurrency,
            EventExecution execution,
            LifecyclePolicy? policy = null,
            int queueCapacity = 32,
            int maxConcurrency = 4,
            Action<Exception>? onError = null) where TEvent : ShellNavigationEvent
        {
            ArgumentNullException.ThrowIfNull(events);
            ArgumentNullException.ThrowIfNull(handler);
            lifecycle.Run(async token =>
            {
                await using var subscription = Register(events, handler, concurrency, execution,
                    queueCapacity, maxConcurrency, error => lifecycle.ReportError(error, onError), lifecycle);
                using var registration = token.Register(static state => ((IDisposable)state!).Dispose(), subscription);
                await Task.Delay(Timeout.Infinite, token);
            }, policy ?? LifecyclePolicies.UntilRemoved);
        }
    }

    private static IAsyncEventSubscription Register<TEvent>(INavigationEvents events,
        Func<TEvent, CancellationToken, Task> handler, EventConcurrency concurrency, EventExecution execution,
        int queueCapacity, int maxConcurrency, Action<Exception>? onError, ShellLifecycle? lifecycle)
        where TEvent : ShellNavigationEvent
    {
        var subscription = new AsyncEventSubscription<TEvent>(handler, concurrency, execution,
            maxConcurrency, queueCapacity, onError, lifecycle);
        subscription.Connect(events);
        if (events is NavigationEventSource source)
        {
            source.Track(subscription.Completion);
        }

        return subscription;
    }
}

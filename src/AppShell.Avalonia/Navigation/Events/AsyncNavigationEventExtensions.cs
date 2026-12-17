namespace AppShell.Avalonia.Navigation.Events;

using Delivery;
using Lifecycle;

public static class AsyncNavigationEventExtensions
{
    extension(INavigationEvents events)
    {
        /// <summary>Register synchronously. The callback never executes inline with navigation.
        /// Sequential and Parallel refuse new arrivals when all slots and the bounded queue are full.</summary>
        public IAsyncEventSubscription Subscribe<TEvent>(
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

        /// <summary>Use Subscribe with an asynchronous handler. Registration is synchronous.</summary>
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public IAsyncEventSubscription SubscribeAsync<TEvent>(
            Func<TEvent, CancellationToken, Task> handler, EventConcurrency concurrency, EventExecution execution,
            int queueCapacity = 32, int maxConcurrency = 4, Action<Exception>? onError = null)
            where TEvent : ShellNavigationEvent =>
            events.Subscribe(handler, concurrency, execution, queueCapacity, maxConcurrency, onError);
    }

    extension(ShellLifecycle lifecycle)
    {
        /// <summary>Subscribe while eligible. Cancellation drains running work before releasing the page scope.</summary>
        /// <returns>Drop statistics for this subscription across active periods.
        /// The lifecycle owns cancellation and unsubscription.</returns>
        public NavigationSubscriptionStatistics Subscribe<TEvent>(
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
            var statistics = new NavigationSubscriptionStatistics();
            lifecycle.Run(async token =>
            {
                await using var subscription = Register(events, handler, concurrency, execution,
                    queueCapacity, maxConcurrency, error => lifecycle.ReportError(error, onError), lifecycle,
                    statistics);
                using var registration = token.Register(static state => ((IDisposable)state!).Dispose(), subscription);
                await Task.Delay(Timeout.Infinite, token);
            }, policy ?? LifecyclePolicies.UntilRemoved);
            return statistics;
        }

        /// <summary>Use Subscribe with an asynchronous handler to bind its lifetime to this lifecycle.</summary>
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public void SubscribeAsync<TEvent>(INavigationEvents events, Func<TEvent, CancellationToken, Task> handler,
            EventConcurrency concurrency, EventExecution execution, LifecyclePolicy? policy = null,
            int queueCapacity = 32, int maxConcurrency = 4, Action<Exception>? onError = null)
            where TEvent : ShellNavigationEvent =>
            lifecycle.Subscribe(events, handler, concurrency, execution, policy, queueCapacity, maxConcurrency,
                onError);
    }

    private static IAsyncEventSubscription Register<TEvent>(INavigationEvents events,
        Func<TEvent, CancellationToken, Task> handler, EventConcurrency concurrency, EventExecution execution,
        int queueCapacity, int maxConcurrency, Action<Exception>? onError, ShellLifecycle? lifecycle,
        NavigationSubscriptionStatistics? statistics = null)
        where TEvent : ShellNavigationEvent
    {
        var subscription = new AsyncEventSubscription<TEvent>(handler, concurrency, execution,
            maxConcurrency, queueCapacity, onError, lifecycle, statistics);
        subscription.Connect(events);
        if (events is NavigationEventSource source)
        {
            source.Track(subscription.Completion);
        }

        return subscription;
    }
}

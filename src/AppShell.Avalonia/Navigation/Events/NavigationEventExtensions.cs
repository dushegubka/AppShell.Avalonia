namespace AppShell.Avalonia.Navigation.Events;

using Lifecycle;

public static class NavigationEventExtensions
{
    extension(ShellLifecycle lifecycle)
    {
        /// <summary>Listen from first activation until removal or only while the given policy permits.</summary>
        public void Subscribe<TEvent>(INavigationEvents events, Action<TEvent> handler, LifecyclePolicy? policy = null)
            where TEvent : ShellNavigationEvent
        {
            ArgumentNullException.ThrowIfNull(events);
            ArgumentNullException.ThrowIfNull(handler);
            lifecycle.Run(async token =>
            {
                using var subscription = events.Subscribe<TEvent>(value =>
                {
                    if (!token.IsCancellationRequested)
                    {
                        handler(value);
                    }
                });
                await Task.Delay(Timeout.Infinite, token);
            }, policy ?? LifecyclePolicies.UntilRemoved);
        }
    }
}

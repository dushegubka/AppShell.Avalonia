namespace AppShell.Avalonia.Navigation.Events;

/// <summary>Read-only totals for one lifecycle subscription. Does not retain the handler or its owner.</summary>
public sealed class NavigationSubscriptionStatistics
{
    private long _dropped;

    internal NavigationSubscriptionStatistics()
    {
    }

    /// <summary>Number of events skipped, superseded before execution or refused by the queue.
    /// Events published while unsubscribed are not counted. Reactivating the owner preserves this count.</summary>
    public long DroppedCount => Volatile.Read(ref _dropped);

    // The subscription lock serializes writers and Lifecycle drains each activation before starting the next.
    internal void RecordDrop() => Volatile.Write(ref _dropped, _dropped + 1);
}

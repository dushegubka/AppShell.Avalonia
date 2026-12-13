namespace AppShell.Avalonia.Navigation.Events;

/// <summary>Dispose stops admission and requests cancellation. DisposeAsync also waits for handlers to exit.</summary>
public interface IAsyncEventSubscription : IDisposable, IAsyncDisposable
{
    /// <summary>Events skipped, replaced before execution or refused by the bounded queue.</summary>
    long DroppedCount { get; }
}

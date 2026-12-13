namespace AppShell.Avalonia.Navigation.Events.Delivery;

using Lifecycle;

/// <summary>One token per invocation. Detect self-waits across awaits without holding onto the handler.</summary>
internal sealed class EventRun : IDisposable
{
    private static readonly AsyncLocal<EventRun?> _current = new();
    private readonly CancellationTokenSource _source = new();
    private Task? _subscription;
    private ShellLifecycle? _lifecycle;

    internal EventRun(Task subscription, ShellLifecycle? lifecycle)
    {
        _subscription = subscription;
        _lifecycle = lifecycle;
    }

    internal static Task? CurrentSubscription => _current.Value?._subscription;
    internal static bool IsRemovingOwner => _current.Value?._lifecycle?.IsRemoved == true;
    internal CancellationToken Token => _source.Token;
    internal Task? Cancellation { get; private set; }

    internal EventRun Enter()
    {
        _current.Value = this;
        return this;
    }

    // Mark cancellation immediately without executing user callbacks on the publishing thread.
    internal void RequestCancellation() => Cancellation ??= _source.CancelAsync();

    public void Dispose()
    {
        _current.Value = null;
        _subscription = null;
        _lifecycle = null;
        _source.Dispose();
    }
}

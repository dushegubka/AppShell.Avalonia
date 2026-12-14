namespace AppShell.Avalonia.Navigation.Session;

using Contracts;

/// <summary>Marks an active dispatch across awaits. Escaped continuations do not stay marked after completion.</summary>
internal sealed class NavigationCallback : IDisposable
{
    private static readonly AsyncLocal<NavigationCallback?> _current = new();
    private readonly NavigationCallback? _parent;
    private volatile bool _active = true;

    internal NavigationCallback()
    {
        _parent = _current.Value;
        _current.Value = this;
    }

    internal static bool IsActive
    {
        get
        {
            for (var item = _current.Value; item is not null; item = item._parent)
            {
                if (item._active)
                {
                    return true;
                }
            }

            return false;
        }
    }

    internal static async ValueTask<NavigationResult> EnterAsync(SemaphoreSlim gate, CancellationToken caller,
        CancellationToken lifetime)
    {
        caller.ThrowIfCancellationRequested();
        if (lifetime.IsCancellationRequested)
        {
            return NavigationResult.HostUnavailable;
        }

        // Only contended requests need a linked token. A callback must never await its own gate.
        if (await gate.WaitAsync(0, caller).ConfigureAwait(false))
        {
            return NavigationResult.Completed;
        }

        if (IsActive)
        {
            return NavigationResult.Rejected;
        }

        using var linked = caller.CanBeCanceled && lifetime.CanBeCanceled
            ? CancellationTokenSource.CreateLinkedTokenSource(caller, lifetime)
            : null;
        var token = linked?.Token ?? (caller.CanBeCanceled ? caller : lifetime);
        try
        {
            await gate.WaitAsync(token).ConfigureAwait(false);
            return NavigationResult.Completed;
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            caller.ThrowIfCancellationRequested();
            return NavigationResult.HostUnavailable;
        }
    }

    public void Dispose()
    {
        _active = false;
        _current.Value = _parent;
    }
}

namespace AppShell.Avalonia.Navigation.Session;

using Contracts;
using Pages;

/// <summary>One waiting budget per stack, shared by dispatch, region attachment and deep links.</summary>
internal sealed class NavigationQueue
{
    internal const int DefaultLimit = 64;
    private int _limit = DefaultLimit;
    private int _waiting;

    internal int Limit
    {
        get => _limit;
        set
        {
            ArgumentOutOfRangeException.ThrowIfNegative(value);
            _limit = value;
        }
    }

    internal bool TryReserve()
    {
        if (Interlocked.Increment(ref _waiting) <= _limit)
        {
            return true;
        }

        Release();
        return false;
    }

    internal void Release() => Interlocked.Decrement(ref _waiting);

    internal async ValueTask<NavigationResult> EnterAsync(SemaphoreSlim gate, CancellationToken caller,
        CancellationToken lifetime, PendingPageOpenings? selection = null, bool acrossWindows = false)
    {
        caller.ThrowIfCancellationRequested();
        if (lifetime.IsCancellationRequested)
        {
            return NavigationResult.HostUnavailable;
        }

        if (await gate.WaitAsync(0, caller).ConfigureAwait(false))
        {
            selection?.BeginSelection();
            return NavigationResult.Completed;
        }

        if (!acrossWindows && NavigationCallback.IsActive)
        {
            return NavigationResult.Rejected;
        }

        if (!TryReserve())
        {
            return NavigationResult.QueueFull;
        }

        var version = selection?.QueueSelection() ?? 0;
        var admitted = false;
        try
        {
            using var linked = caller.CanBeCanceled && lifetime.CanBeCanceled
                ? CancellationTokenSource.CreateLinkedTokenSource(caller, lifetime)
                : null;
            var token = linked?.Token ?? (caller.CanBeCanceled ? caller : lifetime);
            await gate.WaitAsync(token).ConfigureAwait(false);
            admitted = true;
            return NavigationResult.Completed;
        }
        catch (OperationCanceledException) when (caller.IsCancellationRequested || lifetime.IsCancellationRequested)
        {
            caller.ThrowIfCancellationRequested();
            return NavigationResult.HostUnavailable;
        }
        finally
        {
            selection?.EndSelectionWait(version, admitted);
            Release();
        }
    }
}

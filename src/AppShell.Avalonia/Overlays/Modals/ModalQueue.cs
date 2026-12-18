namespace AppShell.Avalonia.Overlays.Modals;

using global::AppShell.Avalonia.Overlays.Results;

/// <summary>UI-owned admission. Only the request holding the turn may construct a top-level modal.</summary>
internal sealed class ModalQueue
{
    private readonly LinkedList<TaskCompletionSource<OverlayDismissal?>> _waiting = [];
    private bool _reserved;

    internal ValueTask<OverlayDismissal?> EnterAsync(bool occupied, int capacity, CancellationToken caller,
        CancellationToken owner)
    {
        if (!_reserved && !occupied && _waiting.Count == 0)
        {
            _reserved = true;
            return default;
        }

        return _waiting.Count >= capacity
            ? ValueTask.FromResult<OverlayDismissal?>(OverlayDismissal.QueueFull)
            : WaitAsync(caller, owner);
    }

    private async ValueTask<OverlayDismissal?> WaitAsync(CancellationToken caller, CancellationToken owner)
    {
        var request = new TaskCompletionSource<OverlayDismissal?>(TaskCreationOptions.RunContinuationsAsynchronously);
        var node = _waiting.AddLast(request);
        using var cancel = caller.Register(() => request.TrySetResult(OverlayDismissal.Cancelled));
        using var removed = owner.Register(() => request.TrySetResult(OverlayDismissal.OwnerClosed));
        try
        {
            return await request.Task;
        }
        finally
        {
            if (node.List is not null)
            {
                _waiting.Remove(node);
            }
        }
    }

    internal void Leave(bool occupied)
    {
        _reserved = false;
        if (!occupied)
        {
            Advance();
        }
    }

    internal void Advance()
    {
        while (!_reserved && _waiting.First is { } next)
        {
            _waiting.RemoveFirst();
            _reserved = next.Value.TrySetResult(null);
        }
    }

    internal void Close()
    {
        foreach (var request in _waiting)
        {
            request.TrySetResult(OverlayDismissal.HostClosed);
        }

        _waiting.Clear();
    }
}

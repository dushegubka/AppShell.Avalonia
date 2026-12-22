namespace AppShell.Avalonia.Navigation.Session;

using global::AppShell.Avalonia.Controls;
using Contracts;

/// <summary>One UI dispatch. Nested navigation can see it only until the operation completes.</summary>
internal sealed class NavigationCallback : IDisposable
{
    private static readonly AsyncLocal<NavigationCallback?> _current = new();
    private NavigationCallback? _parent;
    private readonly CancellationToken _lifetime;
    private NavigationContext? _session;
    private Func<AppShell, Task<NavigationResult>>? _operation;
    private CancellationToken _caller;
    private volatile bool _active;

    private NavigationCallback(NavigationContext session)
    {
        _session = session;
        _lifetime = session.Region is null ? session.WindowToken : session.AttachmentToken;
    }

    internal NavigationCallback(NavigationContext session, Func<AppShell, Task<NavigationResult>> operation,
        CancellationToken caller) : this(session)
    {
        _operation = operation;
        _caller = caller;
    }

    // Lazy roots can start directly from a tab selection, outside a dispatched request.
    internal static NavigationCallback EnterRoot(NavigationContext session)
    {
        var callback = new NavigationCallback(session);
        callback.Enter();
        return callback;
    }

    private void Enter()
    {
        _parent = _current.Value;
        _current.Value = this;
        _active = true;
    }

    internal CancellationToken Lifetime => _lifetime;

    // The existing dispatch context flows through async factories. Checking the pending
    // creation on disposal keeps eager opens and native leave guards out of this check.
    internal static bool IsCreatingFor(CancellationToken owner, bool releasingOnly = false)
    {
        for (var item = _current.Value; item is not null; item = item._parent)
        {
            if (item._active && item._session is { HasPendingCreation: true } session &&
                session.IsWithin(owner, releasingOnly))
            {
                return true;
            }
        }

        return false;
    }

    internal static bool IsActive => Current is not null;
    internal static NavigationContext? ActiveWindow => Current?.Context?.WindowSession;
    internal NavigationContext? Context => _active ? _session : null;
    internal bool IsRootFactory => _operation is null && _active;

    internal static NavigationCallback? Current
    {
        get
        {
            for (var item = _current.Value; item is not null; item = item._parent)
            {
                if (item._active)
                {
                    return item;
                }
            }

            return null;
        }
    }

    internal async Task<NavigationResult> InvokeAsync()
    {
        _caller.ThrowIfCancellationRequested();
        var session = _session!;
        if (_lifetime.IsCancellationRequested || session.AttachedShell is not { } host)
        {
            return session.Reject(NavigationResult.HostUnavailable);
        }

        if (session.Region?.ParentNavigating == true)
        {
            return session.Reject(NavigationResult.Rejected);
        }

        Enter();
        if (session.Regions is { } regions)
        {
            regions.NavigationToken = _caller;
        }

        try
        {
            session.Navigation.RefreshForwardCommand();
            session.EventTracker?.Begin(session.CurrentStack);
            var result = await _operation!(host);
            session.UpdateSelection();
            session.EventTracker?.Finish(result);
            return result;
        }
        catch (Exception error)
        {
            session.EventTracker?.Finish(NavigationResult.Rejected, error);
            throw;
        }
        finally
        {
            if (session.Regions is { } current)
            {
                current.NavigationToken = default;
            }

            Dispose();
        }
    }

    public void Dispose()
    {
        // Application continuations may have captured the execution context.
        _active = false;
        _current.Value = _parent;
        _session = null;
        _operation = null;
        _caller = default;
    }
}

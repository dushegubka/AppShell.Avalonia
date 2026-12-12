namespace AppShell.Avalonia.Navigation;

using Microsoft.Extensions.DependencyInjection;

/// <summary>A single use group. Its resources are released when the last page leaves the stack.</summary>
public sealed class ShellPageGroup
{
    internal const string MissingGroup = "Open this page with a ShellPageGroup in ShellPageOptions.Group.";
    private const string MissingFactory = "Group state requires a page scope factory on the session.";
    private WeakReference<AppShellSession>? _owner;
    private bool _opened;
    private AsyncServiceScope? _scope;
    private int _pages;
    private int _reservations;
    private bool _closed;

    internal Reservation Reserve(AppShellSession session)
    {
        if (!TryBind(session))
        {
            return default;
        }

        _reservations++;
        return new Reservation(this);
    }

    internal readonly struct Reservation : IDisposable
    {
        private readonly ShellPageGroup? _group;

        internal Reservation(ShellPageGroup? group)
        {
            _group = group;
        }

        internal bool Accepted => _group is not null;

        public void Dispose()
        {
            if (_group is not null)
            {
                _group._reservations--;
                _group.ReleaseOwnerIfIdle();
            }
        }
    }

    private void ReleaseOwnerIfIdle()
    {
        if (_pages == 0 && _reservations == 0)
        {
            _owner = null;
        }
    }

    private bool TryBind(AppShellSession session)
    {
        if (_closed)
        {
            return false;
        }

        // Bind before a guarded section change can yield to another window.
        _owner ??= new WeakReference<AppShellSession>(session);
        return _owner.TryGetTarget(out var owner) && ReferenceEquals(owner, session);
    }

    internal void MarkOpened() => _opened = true;

    internal bool TryJoin(AppShellSession session, bool recreatingRoot = false)
    {
        // A declarative root request can be used again after its section is reattached.
        if (recreatingRoot && _closed && _owner is null)
        {
            _closed = false;
            _opened = false;
        }

        if (!TryBind(session))
        {
            return false;
        }

        _pages++;
        return true;
    }

    internal T Resolve<T>() where T : class
    {
        if (_owner is null || !_owner.TryGetTarget(out var owner) || owner.PageScopeFactory is not { } factory)
        {
            throw new InvalidOperationException(MissingFactory);
        }

        _scope ??= factory.CreateAsyncScope();
        return _scope.Value.ServiceProvider.GetRequiredKeyedService<T>(typeof(ShellGroupState<T>));
    }

    internal IAsyncDisposable? Leave()
    {
        if (--_pages > 0)
        {
            return null;
        }

        _closed = _opened;
        ReleaseOwnerIfIdle();
        var scope = _scope;
        _scope = null;
        return scope;
    }
}

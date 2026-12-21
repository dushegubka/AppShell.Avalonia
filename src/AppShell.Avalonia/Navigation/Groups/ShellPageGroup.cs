namespace AppShell.Avalonia.Navigation.Groups;

using Microsoft.Extensions.DependencyInjection;
using global::AppShell.Avalonia.Navigation.Registration;
using global::AppShell.Avalonia.Navigation.Session;

/// <summary>A single use group. Its resources are released when the last page leaves the stack.</summary>
public sealed class ShellPageGroup
{
    internal const string MissingGroup = "Open this page with a ShellPageGroup in PageOptions.Group.";
    private const string MissingFactory = "Group state requires a page scope factory on the session.";
    private WeakReference<NavigationContext>? _owner;
    private bool _opened;
    private AsyncServiceScope? _scope;
    private int _pages;
    private int _reservations;
    private bool _closed;
    internal bool IsClosed => _closed;

    internal ReplayGroup Replay
    {
        get => field ??= new ReplayGroup(this);
        init;
    }

    internal GroupReservation Reserve(NavigationContext session)
    {
        if (!TryBind(session))
        {
            return default;
        }

        _reservations++;
        return new GroupReservation(this);
    }

    internal void ReleaseReservation()
    {
        _reservations--;
        ReleaseOwnerIfIdle();
    }

    private void ReleaseOwnerIfIdle()
    {
        if (_pages == 0 && _reservations == 0)
        {
            _owner = null;
        }
    }

    private bool TryBind(NavigationContext session)
    {
        if (_closed)
        {
            return false;
        }

        // Bind before a guarded section change can yield to another window.
        _owner ??= new WeakReference<NavigationContext>(session);
        return _owner.TryGetTarget(out var owner) && ReferenceEquals(owner, session);
    }

    internal void MarkOpened() => _opened = true;

    internal bool TryJoin(NavigationContext session, bool recreatingRoot = false)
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
        if (_owner is null || !_owner.TryGetTarget(out var owner) ||
            owner.WindowSession.Configuration.PageScopeFactory is not { } factory)
        {
            throw new InvalidOperationException(MissingFactory);
        }

        _scope ??= factory.CreateAsyncScope();
        var services = _scope.Value.ServiceProvider;
        if (services.GetService<NavigationScopeContext>() is { } context)
        {
            context.Owner = owner;
        }

        return services.GetRequiredKeyedService<T>(typeof(ShellGroupState<T>));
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

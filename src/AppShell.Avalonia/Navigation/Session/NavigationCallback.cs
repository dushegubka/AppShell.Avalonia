namespace AppShell.Avalonia.Navigation.Session;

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

    internal static Task<bool> TryEnterAsync(SemaphoreSlim gate, CancellationToken token) =>
        gate.WaitAsync(IsActive ? 0 : Timeout.Infinite, token);

    public void Dispose()
    {
        _active = false;
        _current.Value = _parent;
    }
}

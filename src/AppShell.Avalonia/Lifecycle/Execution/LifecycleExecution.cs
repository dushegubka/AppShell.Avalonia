namespace AppShell.Avalonia.Lifecycle.Execution;

/// <summary>Detect self-waits without keeping the owner alive in captured execution contexts.</summary>
internal sealed class LifecycleExecution : IDisposable
{
    private static readonly AsyncLocal<LifecycleExecution?> _current = new();
    private readonly LifecycleExecution? _parent;
    private volatile ShellLifecycle? _owner;

    internal LifecycleExecution(ShellLifecycle owner)
    {
        _parent = _current.Value;
        _owner = owner;
        _current.Value = this;
    }

    internal static bool OwnedBy(CancellationToken lifetime)
    {
        for (var item = _current.Value; item is not null; item = item._parent)
        {
            if (item._owner is { } owner && (owner.WindowLifetime == lifetime || owner.StackLifetime == lifetime))
            {
                return true;
            }
        }

        return false;
    }

    public void Dispose()
    {
        _owner = null;
        _current.Value = _parent;
    }
}

namespace AppShell.Avalonia.Lifecycle.Execution;

using Navigation.Session;

/// <summary>Detect self-waits without keeping the owner alive in captured execution contexts.</summary>
internal sealed class LifecycleExecution : IDisposable
{
    private static readonly AsyncLocal<LifecycleExecution?> _current = new();
    private readonly LifecycleExecution? _parent;
    private volatile ShellLifecycle? _owner;
    private volatile NavigationContext? _region;

    internal LifecycleExecution(ShellLifecycle owner)
    {
        _parent = _current.Value;
        _owner = owner;
        _region = owner.RegionContext;
        _current.Value = this;
    }

    internal static bool OwnedBy(CancellationToken lifetime)
    {
        for (var item = _current.Value; item is not null; item = item._parent)
        {
            if (item._owner is { } owner && (owner.WindowLifetime == lifetime || owner.StackLifetime == lifetime ||
                                             item._region?.IsWithin(lifetime) == true))
            {
                return true;
            }
        }

        return false;
    }

    internal static bool IsDrainingIn(CancellationToken stack)
    {
        for (var item = _current.Value; item is not null; item = item._parent)
        {
            if (item._owner is { IsDraining: true } owner && owner.StackLifetime == stack ||
                item._region?.IsWithin(stack, releasingOnly: true) == true)
            {
                return true;
            }
        }

        return false;
    }

    public void Dispose()
    {
        _region = null;
        _owner = null;
        _current.Value = _parent;
    }
}

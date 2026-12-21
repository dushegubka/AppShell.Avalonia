namespace AppShell.Avalonia.Navigation.Lifetimes;

using Session;

/// <summary>The queue's completion also identifies the active disposer across awaits and region detachment.</summary>
internal sealed class PageRelease : TaskCompletionSource
{
    private static readonly AsyncLocal<PageRelease?> _current = new();
    private volatile NavigationContext? _owner;
    private PageRelease? _parent;

    internal PageRelease() : base(TaskCreationOptions.RunContinuationsAsynchronously)
    {
    }

    internal void Enter(NavigationContext owner)
    {
        _owner = owner;
        _parent = _current.Value;
        _current.Value = this;
    }

    internal static bool WaitsFor(CancellationToken lifetime, bool releasingOnly = false)
    {
        for (var release = _current.Value; release is not null; release = release._parent)
        {
            if (release._owner is { } owner &&
                (owner.WindowToken == lifetime || owner.IsWithin(lifetime, releasingOnly)))
            {
                return true;
            }
        }

        return false;
    }

    internal void Complete()
    {
        // A task started by application cleanup can outlive the page.
        _owner = null;
        _parent = null;
        SetResult();
    }
}

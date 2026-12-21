namespace AppShell.Avalonia.Navigation.Groups;

/// <summary>History shares a group identity without extending its services' lifetime.</summary>
internal sealed class ReplayGroup
{
    private WeakReference<ShellPageGroup>? _live;

    internal ReplayGroup(ShellPageGroup? original = null)
    {
        if (original is not null)
        {
            _live = new WeakReference<ShellPageGroup>(original);
        }
    }

    internal Guid Id { get; } = Guid.NewGuid();

    internal ShellPageGroup Resolve()
    {
        if (_live is not null && _live.TryGetTarget(out var existing) && !existing.IsClosed)
        {
            return existing;
        }

        var created = new ShellPageGroup { Replay = this };
        _live = new WeakReference<ShellPageGroup>(created);
        return created;
    }
}

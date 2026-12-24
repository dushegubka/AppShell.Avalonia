namespace AppShell.Avalonia.Navigation.State;

using Groups;
using Pages;

/// <summary>Only the target and its immutable input context survive Back. Never store a request,
/// page lifetime, result continuation or ViewModel here.</summary>
internal sealed record PageReplay(
    IReplayTarget Target,
    object? Context,
    PageOptions? ForwardOptions = null,
    ReplayGroup? Group = null,
    WeakReference<object>? WeakKey = null)
{
    internal PageOptions? GetForwardOptions() =>
        WeakKey is not null && WeakKey.TryGetTarget(out var key)
            ? ForwardOptions! with { Key = new ShellPageKey(key) }
            : ForwardOptions;
}

namespace AppShell.Avalonia.Lifecycle;

/// <summary>State of one page or section in its own shell window. Focus is independent of foreground activity.</summary>
public readonly record struct LifecycleState
{
    public bool IsCurrent { get; init; }
    public bool IsSectionSelected { get; init; }
    public bool IsWindowActive { get; init; }
    public bool IsBackground { get; init; }
    public bool HasModalOverlay { get; init; }
    public bool IsRemoved { get; init; }
    public bool IsActive => IsCurrent && !IsBackground;
}

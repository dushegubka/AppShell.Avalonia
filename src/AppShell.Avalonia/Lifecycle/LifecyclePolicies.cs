namespace AppShell.Avalonia.Lifecycle;

public static class LifecyclePolicies
{
    public static bool UntilRemoved(LifecycleState state) => !state.IsRemoved;
    public static bool WhileActive(LifecycleState state) => state.IsActive;
    public static bool WhileCurrent(LifecycleState state) => state.IsCurrent;
    public static bool WhileSectionSelected(LifecycleState state) => state.IsSectionSelected;
    public static bool WhileForeground(LifecycleState state) => !state.IsBackground;
}

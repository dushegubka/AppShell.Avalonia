namespace AppShell.Avalonia.Lifecycle;

public enum LifecycleOperationState
{
    Pending,
    Running,
    Completed,
    Canceling,
    Canceled,
    Failed
}

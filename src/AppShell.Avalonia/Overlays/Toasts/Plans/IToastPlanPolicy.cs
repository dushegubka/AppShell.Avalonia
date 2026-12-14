namespace AppShell.Avalonia.Overlays.Toasts.Plans;

using global::AppShell.Avalonia.Overlays.Toasts.Stack;

/// <summary>Handles matching toasts only. Omitted entries wait for another decision.</summary>
public interface IToastPlanPolicy : IToastStackPolicy
{
    ToastStackExecution Execution { get; }
    TimeSpan? DefaultDuration { get; }
    bool AppliesTo(ToastStackItem item);
    object? SelectData(ToastStackItem item);
    ToastStackPlan Decide(ToastStackSnapshot snapshot, CancellationToken cancellationToken);
}

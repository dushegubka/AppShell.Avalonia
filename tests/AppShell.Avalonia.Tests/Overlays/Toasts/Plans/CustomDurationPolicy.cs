namespace AppShell.Avalonia.Tests.Overlays.Toasts.Plans;

using global::AppShell.Avalonia.Overlays.Toasts.Plans;
using global::AppShell.Avalonia.Overlays.Toasts.Stack;

internal sealed class CustomDurationPolicy : IToastPlanPolicy
{
    public TimeSpan? DefaultDuration { get; set; }
    public ToastStackExecution Execution => ToastStackExecution.Inline;
    public bool AppliesTo(ToastStackItem item) => true;
    public object? SelectData(ToastStackItem item) => null;

    public ToastStackPlan Decide(ToastStackSnapshot snapshot, CancellationToken cancellationToken) =>
        new(snapshot.Items.Select(item => item.Id).ToArray(), []);
}

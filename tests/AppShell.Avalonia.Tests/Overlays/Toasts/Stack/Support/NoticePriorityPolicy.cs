namespace AppShell.Avalonia.Tests.Overlays.Toasts.Stack.Support;

using global::AppShell.Avalonia.Overlays.Toasts.Stack;

internal sealed class NoticePriorityPolicy : IToastStackPolicy
{
    public IEnumerable<ToastStackItem> Order(IReadOnlyList<ToastStackItem> toasts) =>
        toasts.OrderByDescending(toast => toast.Content is ToastTimingNotice notice ? notice.Priority : 0)
            .ThenBy(toast => toast.ArrivalOrder);

    public bool CanPreempt(ToastStackItem incoming, ToastStackItem visible) =>
        incoming.Content is ToastTimingNotice { MayPreempt: true };
}

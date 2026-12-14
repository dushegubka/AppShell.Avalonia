namespace AppShell.Avalonia.Tests.Overlays.Toasts.Stack.Support;

using global::AppShell.Avalonia.Overlays.Toasts.Stack;

internal sealed class FormPriorityPolicy : IToastOrderPolicy
{
    public IEnumerable<ToastStackItem> Order(IReadOnlyList<ToastStackItem> toasts) =>
        toasts.OrderByDescending(toast => toast.Content is PriorityForm form ? form.Priority : 0)
            .ThenBy(toast => toast.ArrivalOrder);

    public bool CanPreempt(ToastStackItem incoming, ToastStackItem visible) => true;
}

namespace AppShell.Avalonia.Tests.Overlays.Toasts.Stack.Support;

using global::AppShell.Avalonia.Overlays.Toasts.Stack;

internal sealed class NotificationsFirstPolicy : IToastStackPolicy
{
    private readonly bool _allowPreemption;

    public NotificationsFirstPolicy(bool allowPreemption)
    {
        _allowPreemption = allowPreemption;
    }

    public IEnumerable<ToastStackItem> Order(IReadOnlyList<ToastStackItem> toasts) =>
        toasts.OrderBy(toast => toast.IsInteractive).ThenBy(toast => toast.ArrivalOrder);

    public bool CanPreempt(ToastStackItem incoming, ToastStackItem visible) => _allowPreemption;
}

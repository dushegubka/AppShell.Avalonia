namespace AppShell.Avalonia.Tests.Overlays.Toasts.Stack.Support;

using global::AppShell.Avalonia.Overlays.Toasts.Stack;

internal sealed class CallbackPolicy : IToastStackPolicy
{
    private readonly Action _onPriority;

    public CallbackPolicy(Action onPriority)
    {
        _onPriority = onPriority;
    }

    public IEnumerable<ToastStackItem> Order(IReadOnlyList<ToastStackItem> toasts)
    {
        _onPriority();
        return toasts.OrderBy(toast => toast.ArrivalOrder);
    }

    public bool CanPreempt(ToastStackItem incoming, ToastStackItem visible) => false;
}

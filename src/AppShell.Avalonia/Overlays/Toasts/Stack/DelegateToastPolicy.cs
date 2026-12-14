namespace AppShell.Avalonia.Overlays.Toasts.Stack;

internal sealed class DelegateToastPolicy : IToastOrderPolicy
{
    private readonly Func<IReadOnlyList<ToastStackItem>, IEnumerable<ToastStackItem>> _order;
    private readonly Func<ToastStackItem, ToastStackItem, bool>? _canPreempt;

    public DelegateToastPolicy(Func<IReadOnlyList<ToastStackItem>, IEnumerable<ToastStackItem>> order,
        Func<ToastStackItem, ToastStackItem, bool>? canPreempt)
    {
        _order = order;
        _canPreempt = canPreempt;
    }

    public IEnumerable<ToastStackItem> Order(IReadOnlyList<ToastStackItem> toasts) => _order(toasts);

    public bool CanPreempt(ToastStackItem incoming, ToastStackItem visible) =>
        _canPreempt?.Invoke(incoming, visible) == true;
}

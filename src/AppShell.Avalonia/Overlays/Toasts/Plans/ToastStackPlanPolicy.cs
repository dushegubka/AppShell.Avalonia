namespace AppShell.Avalonia.Overlays.Toasts.Plans;

using global::AppShell.Avalonia.Overlays.Toasts.Stack;

internal sealed class ToastStackPlanPolicy : IToastStackPolicy
{
    private readonly Func<ToastStackSnapshot, CancellationToken, ToastStackPlan> _decide;
    private readonly Func<ToastStackItem, bool>? _appliesTo;
    private readonly Func<ToastStackItem, object?>? _selectData;

    public ToastStackPlanPolicy(Func<ToastStackSnapshot, CancellationToken, ToastStackPlan> decide,
        Func<ToastStackItem, bool>? appliesTo, ToastStackExecution execution, Func<ToastStackItem, object?>? selectData,
        TimeSpan? defaultDuration)
    {
        _decide = decide;
        _appliesTo = appliesTo;
        Execution = execution;
        _selectData = selectData;
        DefaultDuration = defaultDuration;
    }

    public ToastStackExecution Execution { get; }
    public TimeSpan? DefaultDuration { get; }

    public bool AppliesTo(ToastStackItem item) => _appliesTo?.Invoke(item) ?? true;

    public object? SelectData(ToastStackItem item) => _selectData?.Invoke(item);

    public ToastStackPlan Decide(ToastStackSnapshot snapshot, CancellationToken cancellationToken) =>
        _decide(snapshot, cancellationToken);

    public IEnumerable<ToastStackItem> Order(IReadOnlyList<ToastStackItem> toasts) =>
        ToastStackPolicies.InteractiveFirst.Order(toasts);

    public bool CanPreempt(ToastStackItem incoming, ToastStackItem visible) =>
        ToastStackPolicies.InteractiveFirst.CanPreempt(incoming, visible);
}

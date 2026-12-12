namespace AppShell.Avalonia.Overlays;

using global::AppShell.Avalonia.Overlays.Toasts;
using global::AppShell.Avalonia.Overlays.Toasts.Plans;
using global::AppShell.Avalonia.Overlays.Toasts.Stack;

public static class ToastStackPolicies
{
    public static IToastStackPolicy InteractiveFirst { get; } = Create(
        static toasts => toasts.OrderByDescending(static toast => toast.IsInteractive)
            .ThenBy(static toast => toast.ArrivalOrder),
        static (incoming, visible) => incoming.IsInteractive && !visible.IsInteractive);

    public static IToastStackPolicy Fifo { get; } =
        Create(static toasts => toasts.OrderBy(static toast => toast.ArrivalOrder));

    /// <summary>Creates a policy from an ordering rule and an optional displacement rule.</summary>
    public static IToastStackPolicy Create(
        Func<IReadOnlyList<ToastStackItem>, IEnumerable<ToastStackItem>> order,
        Func<ToastStackItem, ToastStackItem, bool>? canPreempt = null)
    {
        ArgumentNullException.ThrowIfNull(order);
        return new DelegateToastPolicy(order, canPreempt);
    }

    /// <summary>Creates a policy that chooses which matching toasts to display or dismiss.</summary>
    /// <param name="decide">Computes a complete display plan for the matching toasts in the snapshot.</param>
    /// <param name="appliesTo">A quick UI-thread predicate. Null selects every toast.</param>
    /// <param name="execution">Selects inline or background policy evaluation.</param>
    /// <param name="selectData">Optionally copies immutable application data on the UI thread for the decision.</param>
    public static IToastStackPolicy Create(
        Func<ToastStackSnapshot, CancellationToken, ToastStackPlan> decide,
        Func<ToastStackItem, bool>? appliesTo = null,
        ToastStackExecution execution = ToastStackExecution.Inline,
        Func<ToastStackItem, object?>? selectData = null) =>
        CreatePlanPolicy(decide, appliesTo, execution, selectData, defaultDuration: null);

    /// <summary>Creates a display policy with a default duration for its matching text toasts.</summary>
    /// <param name="defaultDuration">Visible time for matching text toasts without an explicit duration.</param>
    /// <param name="decide">Computes a complete display plan for the matching toasts in the snapshot.</param>
    /// <param name="appliesTo">A quick UI-thread predicate. Null selects every toast.</param>
    /// <param name="execution">Selects inline or background policy evaluation.</param>
    /// <param name="selectData">Optionally copies immutable application data on the UI thread for the decision.</param>
    public static IToastStackPolicy Create(
        TimeSpan defaultDuration,
        Func<ToastStackSnapshot, CancellationToken, ToastStackPlan> decide,
        Func<ToastStackItem, bool>? appliesTo = null,
        ToastStackExecution execution = ToastStackExecution.Inline,
        Func<ToastStackItem, object?>? selectData = null) =>
        CreatePlanPolicy(decide, appliesTo, execution, selectData, defaultDuration);

    private static IToastStackPolicy CreatePlanPolicy(
        Func<ToastStackSnapshot, CancellationToken, ToastStackPlan> decide,
        Func<ToastStackItem, bool>? appliesTo,
        ToastStackExecution execution,
        Func<ToastStackItem, object?>? selectData,
        TimeSpan? defaultDuration)
    {
        ArgumentNullException.ThrowIfNull(decide);
        if (!Enum.IsDefined(execution))
        {
            throw new ArgumentOutOfRangeException(nameof(execution));
        }

        if (defaultDuration is { } duration && !ToastLifetime.IsValidDuration(duration))
        {
            throw new ArgumentOutOfRangeException(nameof(defaultDuration));
        }

        return new ToastStackPlanPolicy(decide, appliesTo, execution, selectData, defaultDuration);
    }
}

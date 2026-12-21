namespace AppShell.Avalonia.Overlays.Toasts.Stack;

using global::AppShell.Avalonia.Overlays.Toasts.Plans;

public static class ToastStackPolicies
{
    public static IToastOrderPolicy InteractiveFirst { get; } = OrderBy(
        static toasts => toasts.OrderByDescending(static toast => toast.IsInteractive)
            .ThenBy(static toast => toast.ArrivalOrder),
        static (incoming, visible) => incoming.IsInteractive && !visible.IsInteractive);

    public static IToastOrderPolicy Fifo { get; } =
        OrderBy(static toasts => toasts.OrderBy(static toast => toast.ArrivalOrder));

    /// <summary>Creates a policy from an ordering rule and an optional displacement rule.</summary>
    /// <param name="order">Returns every supplied toast exactly once in the preferred order.</param>
    /// <param name="canPreempt">Determines whether an incoming toast may return a later-ranked visible
    /// toast to the waiting queue. Null disables displacement.</param>
    public static IToastOrderPolicy OrderBy(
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
    /// <param name="defaultDuration">Visible time for matching text toasts without an explicit duration.
    /// Null inherits the region or window default. Interactive toasts require an explicit duration to expire.</param>
    public static IToastPlanPolicy Custom(
        Func<ToastStackSnapshot, CancellationToken, ToastStackPlan> decide,
        Func<ToastStackItem, bool>? appliesTo = null,
        ToastStackExecution execution = ToastStackExecution.Inline,
        Func<ToastStackItem, object?>? selectData = null,
        TimeSpan? defaultDuration = null)
    {
        ArgumentNullException.ThrowIfNull(decide);
        if (!Enum.IsDefined(execution))
        {
            throw new ArgumentOutOfRangeException(nameof(execution));
        }

        ValidateDuration(defaultDuration, nameof(defaultDuration));
        return new ToastStackPlanPolicy(decide, appliesTo, execution, selectData, defaultDuration);
    }

    internal static void ValidateDuration(TimeSpan? value, string parameter)
    {
        if (value is { } duration && !ToastLifetime.IsValidDuration(duration))
        {
            throw new ArgumentOutOfRangeException(parameter);
        }
    }
}

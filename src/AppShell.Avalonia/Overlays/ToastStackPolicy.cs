namespace AppShell.Avalonia.Overlays;

using global::Avalonia;

/// <summary>The information available to a policy when scheduling a toast.</summary>
public readonly record struct ToastStackItem(object Content, ToastKey? Key, bool IsInteractive, Point? Position)
{
    /// <summary>The original arrival order in this host, preserved when a toast is resumed or replaced by key.</summary>
    public long ArrivalOrder { get; init; }
}

/// <summary>Controls scheduling and displacement within the host's limits.</summary>
public interface IToastStackPolicy
{
    /// <summary>Returns every supplied visible and waiting toast exactly once, in preferred order.</summary>
    IEnumerable<ToastStackItem> Order(IReadOnlyList<ToastStackItem> toasts);

    /// <summary>Allows a pending toast to put a later-ranked visible toast back in the queue.</summary>
    bool CanPreempt(ToastStackItem incoming, ToastStackItem visible);
}

public static class ToastStackPolicies
{
    public static IToastStackPolicy InteractiveFirst { get; } = Create(
        static toasts => toasts.OrderByDescending(static toast => toast.IsInteractive)
            .ThenBy(static toast => toast.ArrivalOrder),
        static (incoming, visible) => incoming.IsInteractive && !visible.IsInteractive);

    public static IToastStackPolicy Fifo { get; } = Create(
        static toasts => toasts.OrderBy(static toast => toast.ArrivalOrder));

    /// <summary>Creates a policy from an ordering rule and an optional displacement rule.</summary>
    public static IToastStackPolicy Create(
        Func<IReadOnlyList<ToastStackItem>, IEnumerable<ToastStackItem>> order,
        Func<ToastStackItem, ToastStackItem, bool>? canPreempt = null)
    {
        ArgumentNullException.ThrowIfNull(order);
        return new DelegatePolicy(order, canPreempt);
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

    private sealed class DelegatePolicy : IToastStackPolicy
    {
        private readonly Func<IReadOnlyList<ToastStackItem>, IEnumerable<ToastStackItem>> _order;
        private readonly Func<ToastStackItem, ToastStackItem, bool>? _canPreempt;

        public DelegatePolicy(Func<IReadOnlyList<ToastStackItem>, IEnumerable<ToastStackItem>> order,
            Func<ToastStackItem, ToastStackItem, bool>? canPreempt)
        {
            _order = order;
            _canPreempt = canPreempt;
        }

        public IEnumerable<ToastStackItem> Order(IReadOnlyList<ToastStackItem> toasts) => _order(toasts);

        public bool CanPreempt(ToastStackItem incoming, ToastStackItem visible) =>
            _canPreempt?.Invoke(incoming, visible) == true;
    }
}

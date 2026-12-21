namespace AppShell.Avalonia.Overlays.Toasts.Plans;

using global::Avalonia;
using global::Avalonia.Logging;
using global::Avalonia.Threading;
using global::AppShell.Avalonia.Overlays.Hosting;
using global::AppShell.Avalonia.Overlays.Results;
using global::AppShell.Avalonia.Overlays.Toasts.Stack;

/// <summary>Tracks the policy's scope and commits decisions for the latest scoped snapshot.</summary>
internal sealed class ToastPlanScheduler
{
    private const string InvalidPlan =
        "A toast plan must reference each chosen toast once and only from the supplied snapshot.";

    private const string InvalidPolicyData = "Toast policy data must not include an Avalonia object.";
    internal const string PolicyFailure = "Toast policy failed: {Error}";

    private readonly Dictionary<ToastId, OverlayPresentation> _entries = [];
    private readonly AppShellOverlayHost _host;
    private readonly List<OverlayPresentation> _arrivals = [];
    private Dictionary<ToastId, (OverlayPresentation Original, bool Planned)>? _replacements;
    private List<OverlayPresentation> _approved = [];
    private long _revision;
    private long _startedRevision;
    private bool _evaluating;
    private BackgroundToastDecision? _background;

    internal ToastPlanScheduler(AppShellOverlayHost host)
    {
        _host = host;
    }

    public IToastPlanPolicy? Policy { get; private set; }
    internal TimeSpan? DefaultDuration { get; private set; }

    public IReadOnlyList<OverlayPresentation> Approved => _approved;

    public IEnumerable<OverlayPresentation> Candidates => _entries.Values;

    internal int Count => _entries.Count;
    public bool HasPlan { get; private set; }

    public bool AppliesTo(OverlayPresentation toast, string? replacement = null)
    {
        var item = Describe(toast);
        if (replacement is not null)
        {
            item = item with { Content = replacement };
        }

        while (Policy is { } policy)
        {
            var matches = policy.AppliesTo(item);
            if (ReferenceEquals(Policy, policy))
            {
                return matches;
            }
        }

        return false;
    }

    public bool Contains(OverlayPresentation toast) =>
        _entries.TryGetValue(GetId(toast), out var current) && ReferenceEquals(current, toast);

    public void Add(OverlayPresentation toast)
    {
        _entries.Add(GetId(toast), toast);
        Invalidate();
    }

    internal void Submit(OverlayPresentation toast, OverlayPresentation? previous = null)
    {
        OverlayPresentation? superseded = null;
        if (previous is not null)
        {
            if (_arrivals.Contains(previous))
            {
                // Supersede an undecided request immediately but keep its committed predecessor.
                superseded = previous;
                _arrivals.Remove(previous);
                _entries.Remove(GetId(previous));
            }
            else
            {
                var wasPlanned = Remove(previous);
                (_replacements ??= []).Add(GetId(toast), (previous, wasPlanned));
            }
        }

        _arrivals.Add(toast);
        Add(toast);
        superseded?.Dismiss(OverlayDismissal.Replaced);
        Schedule();
    }

    internal bool IsReplacing(OverlayPresentation toast) =>
        _replacements?.TryGetValue(GetId(toast), out var item) == true && ReferenceEquals(item.Original, toast);

    private void AcceptArrivals(OverlayDismissal reason = OverlayDismissal.Replaced)
    {
        _arrivals.Clear();
        if (_replacements is not { Count: > 0 } replaced)
        {
            return;
        }

        // Detach before notifying. A removal handler may submit another replacement.
        _replacements = null;
        foreach (var item in replaced.Values)
        {
            item.Original.Dismiss(reason);
        }
    }

    public bool Remove(OverlayPresentation toast)
    {
        if (!Contains(toast))
        {
            return false;
        }

        _entries.Remove(GetId(toast));
        _arrivals.Remove(toast);
        if (_replacements?.Remove(GetId(toast), out var item) == true && !item.Original.IsClosed)
        {
            _host.Stack.RestoreKey(toast, item.Original);
            if (item.Planned)
            {
                _entries.Add(GetId(item.Original), item.Original);
            }
        }

        _approved.Remove(toast);
        Invalidate();
        return true;
    }

    public OverlayPresentation[] Reset(IToastPlanPolicy? policy, TimeSpan? defaultDuration,
        OverlayDismissal reason = OverlayDismissal.Replaced)
    {
        var previous = _entries.Values.ToArray();
        _entries.Clear();
        _approved.Clear();
        HasPlan = false;
        Policy = policy;
        DefaultDuration = defaultDuration;
        _background?.Detach();
        Invalidate();
        _background = null;
        AcceptArrivals(reason);
        return previous;
    }

    public void Refresh()
    {
        Invalidate();
        Schedule();
    }

    public void Schedule()
    {
        if (_evaluating || _background is not null || _startedRevision == _revision ||
            Policy is not { } policy || !ReferenceEquals(policy, _host.ToastStackPolicy) || _entries.Count == 0)
        {
            return;
        }

        var revision = _revision;
        _startedRevision = revision;
        _evaluating = true;
        try
        {
            var snapshot = Capture(policy);
            if (revision != _revision)
            {
                return;
            }

            if (policy.Execution == ToastStackExecution.Background)
            {
                _background = new BackgroundToastDecision(this);
                _ = _background.EvaluateAsync(policy, snapshot, revision);
            }
            else
            {
                Complete(policy.Decide(snapshot, CancellationToken.None), null, snapshot, revision);
            }
        }
        catch (Exception exception)
        {
            Reject(exception, revision);
        }
        finally
        {
            _evaluating = false;
            if (revision != _revision)
            {
                Dispatcher.UIThread.Post(Schedule);
            }
        }
    }

    private static ToastId GetId(OverlayPresentation toast) => new(toast.Toast.ArrivalOrder);

    internal static ToastStackItem Describe(OverlayPresentation toast) =>
        new(toast.Content, toast.Toast.Key, toast.Toast.IsInteractive, toast.Toast.Position)
        {
            ArrivalOrder = toast.Toast.ArrivalOrder
        };

    private void Invalidate()
    {
        _revision++;
        _background?.Cancel();
    }

    private ToastStackSnapshot Capture(IToastPlanPolicy policy)
    {
        // Copy the entries before calling application callbacks, which can reenter the host.
        var entries = _entries.Values.ToArray();
        var items = new ToastStackCandidate[entries.Length];
        for (var index = 0; index < entries.Length; index++)
        {
            var toast = entries[index];
            var item = Describe(toast);
            var data = policy.SelectData(item);
            if (data is AvaloniaObject)
            {
                throw new InvalidOperationException(InvalidPolicyData);
            }

            items[index] = new ToastStackCandidate(GetId(toast), item.ArrivalOrder, item.Key,
                item.IsInteractive, _host.Stack.Toasts.Contains(toast), item.Position, data);
        }

        Array.Sort(items, static (left, right) => left.ArrivalOrder.CompareTo(right.ArrivalOrder));
        return new ToastStackSnapshot(Array.AsReadOnly(items));
    }

    internal void CompleteBackground(ToastStackPlan? plan, Exception? error, ToastStackSnapshot snapshot, long revision)
    {
        _background = null;
        Complete(plan, error, snapshot, revision);
        Schedule();
    }

    private void Complete(ToastStackPlan? plan, Exception? error, ToastStackSnapshot snapshot, long revision)
    {
        if (!IsCurrent(revision))
        {
            return;
        }

        foreach (var item in snapshot.Items)
        {
            var toast = _entries[item.Id];
            if (toast.IsClosed || item.IsVisible != _host.Stack.Toasts.Contains(toast))
            {
                Invalidate();
                return;
            }
        }

        if (error is not null)
        {
            Reject(error, revision);
            return;
        }

        List<OverlayPresentation> approved;
        List<OverlayPresentation> dismissed;
        try
        {
            var used = new HashSet<ToastId>();
            if (plan is null || !TryResolve(plan.ShowInOrder, used, out approved) ||
                !TryResolve(plan.Dismiss, used, out dismissed))
            {
                throw new InvalidOperationException(InvalidPlan);
            }
        }
        catch (Exception exception)
        {
            Reject(exception, revision);
            return;
        }

        if (!IsCurrent(revision))
        {
            return;
        }

        if (_arrivals.Count > 0 && !_host.Plans.FitsQueue(this, approved, dismissed.Count))
        {
            // Retry without the newest uncommitted request. Never hide a survivor on a rejected plan.
            var arrival = _arrivals[^1];
            Remove(arrival);
            arrival.Dismiss(OverlayDismissal.QueueFull);
            return;
        }

        AcceptArrivals();
        if (!IsCurrent(revision))
        {
            return;
        }

        _approved = approved;
        HasPlan = true;
        foreach (var toast in dismissed)
        {
            _entries.Remove(GetId(toast));
        }

        _host.Plans.ApplyToastPlan(dismissed, OverlayDismissal.DismissedByPolicy);
    }

    private bool TryResolve(IReadOnlyList<ToastId>? ids, HashSet<ToastId> used, out List<OverlayPresentation> toasts)
    {
        toasts = new List<OverlayPresentation>(ids?.Count ?? 0);
        if (ids is null)
        {
            return false;
        }

        for (var index = 0; index < ids.Count; index++)
        {
            var id = ids[index];
            if (!used.Add(id) || !_entries.TryGetValue(id, out var toast))
            {
                return false;
            }

            toasts.Add(toast);
        }

        return true;
    }

    private bool IsCurrent(long revision) =>
        revision == _revision && Policy is { } policy && ReferenceEquals(policy, _host.ToastStackPolicy);

    private void Reject(Exception error, long revision)
    {
        if (!IsCurrent(revision))
        {
            return;
        }

        Logger.TryGet(LogEventLevel.Error, LogArea.Control)?.Log(this, PolicyFailure, error);
        var dismissed = _entries.Values.ToArray();
        _entries.Clear();
        _approved.Clear();
        HasPlan = false;
        AcceptArrivals();
        _host.Plans.ApplyToastPlan(dismissed, OverlayDismissal.PolicyFailed);
    }
}

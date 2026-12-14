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
    private readonly Func<OverlayPresentation, bool> _isVisible;
    private readonly Func<IToastPlanPolicy, bool> _isActivePolicy;
    private readonly Action<IReadOnlyList<OverlayPresentation>, OverlayDismissal> _apply;
    private List<OverlayPresentation> _approved = [];
    private long _revision;
    private long _startedRevision;
    private bool _evaluating;
    private BackgroundToastDecision? _background;

    public ToastPlanScheduler(Func<OverlayPresentation, bool> isVisible,
        Func<IToastPlanPolicy, bool> isActivePolicy,
        Action<IReadOnlyList<OverlayPresentation>, OverlayDismissal> apply)
    {
        _isVisible = isVisible;
        _isActivePolicy = isActivePolicy;
        _apply = apply;
    }

    public IToastPlanPolicy? Policy { get; private set; }

    public IReadOnlyList<OverlayPresentation> Approved => _approved;

    public IEnumerable<OverlayPresentation> Candidates => _entries.Values;

    internal int Count => _entries.Count;
    public bool HasPlan { get; private set; }

    public bool AppliesTo(OverlayPresentation toast)
    {
        var item = Describe(toast);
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

    public bool Remove(OverlayPresentation toast)
    {
        if (!Contains(toast))
        {
            return false;
        }

        _entries.Remove(GetId(toast));
        _approved.Remove(toast);
        Invalidate();
        return true;
    }

    public OverlayPresentation[] Reset(IToastPlanPolicy? policy)
    {
        var previous = _entries.Values.ToArray();
        _entries.Clear();
        _approved.Clear();
        HasPlan = false;
        Policy = policy;
        Invalidate();
        _background = null;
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
            Policy is not { } policy || !_isActivePolicy(policy) || _entries.Count == 0)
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
                _background = new BackgroundToastDecision();
                _ = EvaluateInBackgroundAsync(policy, snapshot, revision, _background);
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

    private static ToastId GetId(OverlayPresentation toast) => new(toast.ToastArrivalOrder);

    internal static ToastStackItem Describe(OverlayPresentation toast) =>
        new(toast.Content, toast.ToastKey, toast.IsBackDismissible, toast.RequestedToastPosition)
        {
            ArrivalOrder = toast.ToastArrivalOrder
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
                item.IsInteractive, _isVisible(toast), item.Position, data);
        }

        Array.Sort(items, static (left, right) => left.ArrivalOrder.CompareTo(right.ArrivalOrder));
        return new ToastStackSnapshot(Array.AsReadOnly(items));
    }

    private async Task EvaluateInBackgroundAsync(IToastPlanPolicy policy, ToastStackSnapshot snapshot,
        long revision, BackgroundToastDecision decision)
    {
        ToastStackPlan? plan = null;
        Exception? error = null;
        try
        {
            var token = decision.Token;
            plan = await Task.Run(() => policy.Decide(snapshot, token), token).ConfigureAwait(false);
        }
        catch (Exception exception)
        {
            error = exception;
        }

        Dispatcher.UIThread.Post(() => CompleteBackground(plan, error, snapshot, revision, decision));
    }

    private void CompleteBackground(ToastStackPlan? plan, Exception? error, ToastStackSnapshot snapshot,
        long revision, BackgroundToastDecision decision)
    {
        _ = decision.DisposeAsync();
        if (!ReferenceEquals(_background, decision))
        {
            return;
        }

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
            if (toast.IsClosed || item.IsVisible != _isVisible(toast))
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

        _approved = approved;
        HasPlan = true;
        foreach (var toast in dismissed)
        {
            _entries.Remove(GetId(toast));
        }

        _apply(dismissed, OverlayDismissal.DismissedByPolicy);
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
        revision == _revision && Policy is { } policy && _isActivePolicy(policy);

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
        _apply(dismissed, OverlayDismissal.PolicyFailed);
    }
}

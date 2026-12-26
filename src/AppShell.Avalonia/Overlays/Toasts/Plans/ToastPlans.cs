namespace AppShell.Avalonia.Overlays.Toasts.Plans;

using global::Avalonia.Logging;
using global::Avalonia.Threading;
using global::AppShell.Avalonia.Overlays.Hosting;
using global::AppShell.Avalonia.Overlays.Results;
using global::AppShell.Avalonia.Overlays.Toasts.Stack;

internal sealed class ToastPlans
{
    internal ToastPlanScheduler? Scheduler { get; private set; }

    private readonly AppShellOverlayHost _host;

    internal ToastPlans(AppShellOverlayHost host)
    {
        _host = host;
    }

    internal IToastOrderPolicy OrderingPolicy =>
        _host.ToastStackPolicy as IToastOrderPolicy ?? ToastStackPolicies.InteractiveFirst;

    internal void ChangeToastPolicy(bool throwOnInvalidOrder = true, IToastStackPolicy? previous = null)
    {
        var next = _host.ToastStackPolicy as IToastPlanPolicy;
        if (!ReferenceEquals(next, Scheduler?.Policy))
        {
            if (_host.Stack.NotifyingToastCollection || _host.Ordering.IsUpdating)
            {
                _host.Ordering.Invalidate();
                // The order being replaced may itself have initiated this rollback.
                var prior = _host.Ordering.IsUpdating ? null : previous;
                Dispatcher.UIThread.Post(() => ChangeToastPolicy(throwOnInvalidOrder: false, prior));
                return;
            }

            // The property is already set, but the prior scheduler still owns its candidates
            // until the new policy finishes classifying them.
            var fallback = Scheduler?.Policy ?? previous ?? ToastStackPolicies.InteractiveFirst;
            try
            {
                ConfigureToastPlan(next);
            }
            catch (Exception error)
            {
                if (ReferenceEquals(next, _host.ToastStackPolicy))
                {
                    _host.SetCurrentValue(AppShellOverlayHost.ToastStackPolicyProperty, fallback);
                }

                if (throwOnInvalidOrder)
                {
                    throw;
                }

                Logger.TryGet(LogEventLevel.Error, LogArea.Control)
                    ?.Log(_host, ToastPlanScheduler.PolicyFailure, error);
                return;
            }
        }

        _host.Ordering.UpdateVisibleToasts(throwOnInvalidOrder, previous);
        Scheduler?.Schedule();
    }

    internal bool TryAdmit(OverlayPresentation toast, out ToastPlanScheduler? matching)
    {
        matching = null;
        if (!QueueIsFull(toast.Toast.IsInteractive))
        {
            if (Scheduler?.Policy is null)
            {
                return true;
            }

            if (!TryClassifyToast(toast, out matching))
            {
                return false;
            }

            // The application's filter may have enqueued another toast.
            if (!QueueIsFull(toast.Toast.IsInteractive) &&
                (_host.MaxPendingToasts > 0 || matching?.Policy?.Execution != ToastStackExecution.Background))
            {
                return true;
            }
        }

        toast.Dismiss(OverlayDismissal.QueueFull);
        return false;
    }

    internal void SubmitPlan(ToastPlanScheduler plan, OverlayPresentation toast, OverlayPresentation? superseded = null)
    {
        plan.Submit(toast, superseded);
        // A policy can change during Decide and move the request to another queue.
        if (_host.MaxPendingToasts == 0 && !toast.IsClosed && !_host.Stack.Toasts.Contains(toast))
        {
            toast.Dismiss(OverlayDismissal.QueueFull);
        }
    }

    private int WaitingCount(int limit)
    {
        var waiting = _host.Stack.Pending.Count;
        if (Scheduler is { Count: > 0 } plan)
        {
            waiting += plan.Count;
            if (waiting >= limit)
            {
                foreach (var visible in _host.Stack.Toasts)
                {
                    if (plan.Contains(visible))
                    {
                        waiting--;
                    }
                }
            }
        }

        return waiting;
    }

    // Only a policy change or a lower limit can overflow an already admitted queue.
    internal void TrimWaiting()
    {
        var limit = _host.MaxPendingToasts;
        if (WaitingCount(limit) <= limit)
        {
            return;
        }

        IEnumerable<OverlayPresentation> waiting = _host.Stack.Pending;
        if (Scheduler is { Count: > 0 } plan)
        {
            waiting = waiting.Concat(plan.Candidates.Where(item => !_host.Stack.Toasts.Contains(item)));
        }

        // Snapshot only the exceptional overflow path. Callbacks can modify the active policy.
        var excess = waiting.Where(static item => !item.IsClosed)
            .OrderBy(static item => item.Toast.ArrivalOrder).Skip(limit).ToArray();
        foreach (var item in excess)
        {
            item.Dismiss(OverlayDismissal.QueueFull);
        }
    }

    internal bool QueueIsFull(bool interactive)
    {
        var limit = _host.MaxPendingToasts;
        var waiting = WaitingCount(limit);
        if (limit > 0)
        {
            return waiting >= limit;
        }

        return waiting != 0 || _host.Stack.Toasts.Count >= _host.Stack.VisibleToastLimit ||
               _host.Stack.NotifyingToastCollection ||
               _host.Ordering.IsUpdating || interactive && !_host.Stack.HasInteractiveToastSlot;
    }

    internal bool TryClassifyToast(OverlayPresentation presentation, out ToastPlanScheduler? matchingPlan)
    {
        matchingPlan = null;
        if (Scheduler is not { Policy: not null } plan)
        {
            return true;
        }

        var services = _host.Services;
        if (plan.AppliesTo(presentation) && ReferenceEquals(plan.Policy, _host.ToastStackPolicy))
        {
            matchingPlan = plan;
        }

        return presentation.CanMount(_host, services);
    }

    private void ConfigureToastPlan(IToastPlanPolicy? policy)
    {
        var plan = Scheduler ??= new ToastPlanScheduler(_host);
        var duration = policy?.DefaultDuration;
        ToastStackPolicies.ValidateDuration(duration, nameof(IToastPlanPolicy.DefaultDuration));
        var candidates = policy is null
            ? []
            : _host.Stack.Toasts.Concat(_host.Stack.Pending)
                .Concat(plan.Candidates.Where(toast => !_host.Stack.Toasts.Contains(toast))).ToArray();
        var selected = policy is null
            ? []
            : candidates.Where(toast => policy.AppliesTo(ToastPlanScheduler.Describe(toast))).ToArray();
        if (!ReferenceEquals(policy, _host.ToastStackPolicy as IToastPlanPolicy))
        {
            return;
        }

        foreach (var toast in plan.Reset(policy, duration))
        {
            if (!_host.Stack.Toasts.Contains(toast))
            {
                _host.Stack.Enqueue(toast);
            }
        }

        foreach (var toast in selected)
        {
            if (!toast.IsClosed)
            {
                _host.Stack.RemovePending(toast);
                plan.Add(toast);
            }
        }
    }

    internal void ApplyToastPlan(IReadOnlyList<OverlayPresentation> dismissed, OverlayDismissal reason)
    {
        foreach (var toast in dismissed)
        {
            toast.Dismiss(reason);
        }

        _host.Ordering.UpdateVisibleToasts();
    }
}

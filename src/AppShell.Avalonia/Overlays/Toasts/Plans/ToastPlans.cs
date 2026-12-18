namespace AppShell.Avalonia.Overlays.Toasts.Plans;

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

    internal void ChangeToastPolicy(bool throwOnInvalidOrder = true)
    {
        var next = _host.ToastStackPolicy as IToastPlanPolicy;
        if (!ReferenceEquals(next, Scheduler?.Policy))
        {
            if (_host.Stack.NotifyingToastCollection || _host.Ordering.IsUpdating)
            {
                _host.Ordering.Invalidate();
                Dispatcher.UIThread.Post(() => ChangeToastPolicy(throwOnInvalidOrder: false));
                return;
            }

            ConfigureToastPlan(next);
        }

        _host.Ordering.UpdateVisibleToasts(throwOnInvalidOrder);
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

    internal void SubmitPlan(ToastPlanScheduler plan, OverlayPresentation toast)
    {
        plan.Add(toast);
        plan.Schedule();
        // A policy can change during Decide and move the request to another queue.
        if (_host.MaxPendingToasts == 0 && !toast.IsClosed && !_host.Stack.Toasts.Contains(toast))
        {
            toast.Dismiss(OverlayDismissal.QueueFull);
        }
    }

    internal bool QueueIsFull(bool interactive)
    {
        var limit = _host.MaxPendingToasts;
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

        return CanAdmitToast(presentation, services);
    }

    internal void Reclassify(OverlayPresentation toast, bool matches)
    {
        if (Scheduler is not { Policy: not null } plan)
        {
            return;
        }

        if (toast.IsClosed || !ReferenceEquals(plan.Policy, _host.ToastStackPolicy))
        {
            return;
        }

        if (matches)
        {
            if (plan.Contains(toast))
            {
                plan.Refresh();
                return;
            }

            _host.Stack.RemovePending(toast);
            plan.Add(toast);
        }
        else if (plan.Remove(toast))
        {
            if (!_host.Stack.Toasts.Contains(toast))
            {
                _host.Stack.Enqueue(toast);
            }

            _host.Ordering.UpdateVisibleToasts();
        }

        plan.Schedule();
    }

    internal bool CanAdmitToast(OverlayPresentation presentation, OverlayServices? services) =>
        presentation.CanMount(_host, services);

    private void ConfigureToastPlan(IToastPlanPolicy? policy)
    {
        var plan = Scheduler ??= new ToastPlanScheduler(
            _host.Stack.Toasts.Contains, current => ReferenceEquals(current, _host.ToastStackPolicy), ApplyToastPlan);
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

        foreach (var toast in plan.Reset(policy))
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

    private void ApplyToastPlan(IReadOnlyList<OverlayPresentation> dismissed, OverlayDismissal reason)
    {
        foreach (var toast in dismissed)
        {
            toast.Dismiss(reason);
        }

        _host.Ordering.UpdateVisibleToasts();
    }

    internal void ReconcilePlannedToasts()
    {
        if (Scheduler is not { HasPlan: true, Policy: { } policy } plan ||
            !ReferenceEquals(policy, _host.ToastStackPolicy))
        {
            return;
        }

        var visibleSlots = _host.Stack.VisibleToastLimit;
        var interactiveSlots = _host.MaxVisibleInteractiveToasts ?? int.MaxValue;
        foreach (var toast in _host.Stack.Toasts)
        {
            if (!plan.Contains(toast))
            {
                visibleSlots--;
                if (toast.Toast.IsInteractive)
                {
                    interactiveSlots--;
                }
            }
        }

        var target = new List<OverlayPresentation>(Math.Min(plan.Approved.Count, Math.Max(0, visibleSlots)));
        foreach (var toast in plan.Approved)
        {
            if (visibleSlots <= 0)
            {
                break;
            }

            if (toast.IsClosed || !plan.Contains(toast) || (toast.Toast.IsInteractive && interactiveSlots <= 0))
            {
                continue;
            }

            target.Add(toast);
            visibleSlots--;
            if (toast.Toast.IsInteractive)
            {
                interactiveSlots--;
            }
        }

        var hidden = false;
        for (var index = _host.Stack.Toasts.Count - 1; index >= 0 && !_host.Ordering.IsInvalidated; index--)
        {
            var toast = _host.Stack.Toasts[index];
            if (plan.Contains(toast) && !target.Contains(toast))
            {
                _host.Stack.HideVisibleToast(toast);
                hidden = true;
            }
        }

        foreach (var toast in target)
        {
            if (_host.Ordering.IsInvalidated)
            {
                return;
            }

            if (!_host.Stack.Toasts.Contains(toast))
            {
                _host.Stack.AddVisibleToast(toast, policy.DefaultDuration);
            }
        }

        var next = 0;
        for (var index = 0;
             index < _host.Stack.Toasts.Count && next < target.Count && !_host.Ordering.IsInvalidated;
             index++)
        {
            if (plan.Contains(_host.Stack.Toasts[index]))
            {
                _host.Stack.MovePlannedToast(target[next++], index);
            }
        }

        if (hidden && !_host.Ordering.IsInvalidated && _host.Stack.Pending.Count > 0)
        {
            _host.Ordering.ReconcileVisibleToasts();
        }
    }
}

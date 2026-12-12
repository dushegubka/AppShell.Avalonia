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

    internal IToastStackPolicy LegacyToastStackPolicy =>
        _host.ToastStackPolicy is ToastStackPlanPolicy ? ToastStackPolicies.InteractiveFirst : _host.ToastStackPolicy;

    internal void ChangeToastPolicy(bool throwOnInvalidOrder = true)
    {
        var next = _host.ToastStackPolicy as ToastStackPlanPolicy;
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

    internal bool CanAdmitToast(OverlayPresentation presentation, OverlayServices? services)
    {
        if (presentation.IsClosed)
        {
            return false;
        }

        if (!ReferenceEquals(services, _host.Services))
        {
            presentation.Dismiss(OverlayDismissal.HostClosed);
            return false;
        }

        return true;
    }

    private void ConfigureToastPlan(ToastStackPlanPolicy? policy)
    {
        var plan = Scheduler ??= new ToastPlanScheduler(
            _host.Stack.Toasts.Contains, policy => ReferenceEquals(policy, _host.ToastStackPolicy), ApplyToastPlan);
        var candidates = policy is null
            ? []
            : _host.Stack.Toasts.Concat(_host.Stack.Pending)
                .Concat(plan.Candidates.Where(toast => !_host.Stack.Toasts.Contains(toast))).ToArray();
        var selected = policy is null
            ? []
            : candidates.Where(toast => policy.AppliesTo(ToastPlanScheduler.Describe(toast))).ToArray();
        if (!ReferenceEquals(policy, _host.ToastStackPolicy as ToastStackPlanPolicy))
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
                if (toast.IsBackDismissible)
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

            if (toast.IsClosed || !plan.Contains(toast) || (toast.IsBackDismissible && interactiveSlots <= 0))
            {
                continue;
            }

            target.Add(toast);
            visibleSlots--;
            if (toast.IsBackDismissible)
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

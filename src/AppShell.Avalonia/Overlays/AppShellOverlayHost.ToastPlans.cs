namespace AppShell.Avalonia.Overlays;

using global::Avalonia.Threading;

public sealed partial class AppShellOverlayHost
{
    private ToastPlanScheduler? _toastPlanScheduler;

    private IToastStackPolicy LegacyToastStackPolicy =>
        ToastStackPolicy is ToastStackPlanPolicy ? ToastStackPolicies.InteractiveFirst : ToastStackPolicy;

    /// <summary>Recalculates the display plan when application state used by the policy changes.</summary>
    public void RefreshToastStackPolicy()
    {
        Dispatcher.UIThread.VerifyAccess();
        _toastPlanScheduler?.Refresh();
    }

    private void ChangeToastPolicy(bool throwOnInvalidOrder = true)
    {
        var next = ToastStackPolicy as ToastStackPlanPolicy;
        if (!ReferenceEquals(next, _toastPlanScheduler?.Policy))
        {
            if (_notifyingToastCollection || _updatingVisibleToasts)
            {
                _toastUpdateInvalidated = true;
                Dispatcher.UIThread.Post(() => ChangeToastPolicy(throwOnInvalidOrder: false));
                return;
            }

            ConfigureToastPlan(next);
        }

        UpdateVisibleToasts(throwOnInvalidOrder);
        _toastPlanScheduler?.Schedule();
    }

    private bool TryClassifyToast(OverlayPresentation presentation, out ToastPlanScheduler? matchingPlan)
    {
        matchingPlan = null;
        if (_toastPlanScheduler is not { Policy: not null } plan)
        {
            return true;
        }

        var services = _services;
        if (plan.AppliesTo(presentation) && ReferenceEquals(plan.Policy, ToastStackPolicy))
        {
            matchingPlan = plan;
        }

        return CanAdmitToast(presentation, services);
    }

    private bool CanAdmitToast(OverlayPresentation presentation, OverlayServices? services)
    {
        if (presentation.IsClosed)
        {
            return false;
        }

        if (!ReferenceEquals(services, _services))
        {
            presentation.Dismiss(OverlayDismissal.HostClosed);
            return false;
        }

        return true;
    }

    private void ConfigureToastPlan(ToastStackPlanPolicy? policy)
    {
        var plan = _toastPlanScheduler ??= new ToastPlanScheduler(
            _toasts.Contains, policy => ReferenceEquals(policy, ToastStackPolicy), ApplyToastPlan);
        var candidates = policy is null
            ? []
            : _toasts.Concat(_pendingToasts).Concat(plan.Candidates.Where(toast => !_toasts.Contains(toast))).ToArray();
        var selected = policy is null
            ? []
            : candidates.Where(toast => policy.AppliesTo(ToastPlanScheduler.Describe(toast))).ToArray();
        if (!ReferenceEquals(policy, ToastStackPolicy as ToastStackPlanPolicy))
        {
            return;
        }

        foreach (var toast in plan.Reset(policy))
        {
            if (!_toasts.Contains(toast))
            {
                _pendingToasts.AddLast(toast);
            }
        }

        foreach (var toast in selected)
        {
            if (!toast.IsClosed)
            {
                _pendingToasts.Remove(toast);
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

        UpdateVisibleToasts();
    }

    private void ReconcilePlannedToasts()
    {
        if (_toastPlanScheduler is not { HasPlan: true, Policy: { } policy } plan ||
            !ReferenceEquals(policy, ToastStackPolicy))
        {
            return;
        }

        var visibleSlots = VisibleToastLimit;
        var interactiveSlots = MaxVisibleInteractiveToasts ?? int.MaxValue;
        foreach (var toast in _toasts)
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
        for (var index = _toasts.Count - 1; index >= 0 && !_toastUpdateInvalidated; index--)
        {
            var toast = _toasts[index];
            if (plan.Contains(toast) && !target.Contains(toast))
            {
                HideVisibleToast(toast);
                hidden = true;
            }
        }

        foreach (var toast in target)
        {
            if (_toastUpdateInvalidated)
            {
                return;
            }

            if (!_toasts.Contains(toast))
            {
                AddVisibleToast(toast, policy.DefaultDuration);
            }
        }

        var next = 0;
        for (var index = 0; index < _toasts.Count && next < target.Count && !_toastUpdateInvalidated; index++)
        {
            if (plan.Contains(_toasts[index]))
            {
                MovePlannedToast(target[next++], index);
            }
        }

        if (hidden && !_toastUpdateInvalidated && _pendingToasts.Count > 0)
        {
            ReconcileVisibleToasts();
        }
    }

    private void MovePlannedToast(OverlayPresentation toast, int index)
    {
        var previousIndex = _toasts.IndexOf(toast);
        if (previousIndex == index)
        {
            return;
        }

        ChangeToasts(() =>
        {
            _toasts.Move(previousIndex, index);
            var view = ToastViewFor(toast);
            var viewIndex = 0;
            for (var i = 0; i < index; i++)
            {
                if (ReferenceEquals(ToastViewFor(_toasts[i]), view))
                {
                    viewIndex++;
                }
            }

            view.Move(view.IndexOf(toast), viewIndex);
        });
    }
}

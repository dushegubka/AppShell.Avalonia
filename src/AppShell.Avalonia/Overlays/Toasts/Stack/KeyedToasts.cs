namespace AppShell.Avalonia.Overlays.Toasts.Stack;

using global::AppShell.Avalonia.Overlays.Hosting;
using global::AppShell.Avalonia.Overlays.Results;
using global::AppShell.Avalonia.Overlays.Toasts.Plans;

/// <summary>One current request per key. A pending policy decision can still restore the committed toast.</summary>
internal sealed class KeyedToasts
{
    private readonly AppShellOverlayHost _host;
    private readonly Dictionary<ToastKey, OverlayPresentation> _current = [];
    private Dictionary<ToastKey, (OverlayPresentation Original, bool Planned)>? _replacements;

    internal KeyedToasts(AppShellOverlayHost host)
    {
        _host = host;
    }

    internal bool UpdateToast(ToastKey key, string message, TimeSpan? duration, double? progress)
    {
        if (!_current.TryGetValue(key, out var presentation) || presentation.IsClosed)
        {
            return false;
        }

        // Evaluate user code before publishing a change to the entry or its running timer.
        IToastPlanPolicy? classifiedBy = null;
        var matches = false;
        if (!Equals(presentation.Content, message) && _host.Plans.Scheduler is { Policy: not null } plan)
        {
            matches = plan.AppliesTo(presentation, message);
            classifiedBy = plan.Policy;
            if (presentation.IsClosed)
            {
                return false;
            }
        }

        if (duration is { } remaining)
        {
            presentation.Toast.Lifetime?.Reset(remaining);
        }

        presentation.UpdateToastContent(message, progress);
        // Content notifications can synchronously replace the policy or update the same toast.
        if (classifiedBy is not null && ReferenceEquals(classifiedBy, _host.ToastStackPolicy) &&
            Equals(presentation.Content, message))
        {
            Reclassify(presentation, matches);
        }

        return true;
    }

    private void Reclassify(OverlayPresentation toast, bool matches)
    {
        if (_host.Plans.Scheduler is not { Policy: not null } plan)
        {
            return;
        }

        if (toast.IsClosed || !ReferenceEquals(plan.Policy, _host.ToastStackPolicy))
        {
            return;
        }

        var services = _host.Services;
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
        else if (TransferToStack(plan, toast))
        {
            if (toast.CanMount(_host, services) && !_host.Stack.Toasts.Contains(toast))
            {
                _host.Stack.Enqueue(toast);
            }

            _host.Ordering.UpdateVisibleToasts();
        }

        plan.Schedule();
    }

    internal void ShowToast(OverlayPresentation presentation, ToastKey key)
    {
        presentation.Toast.Key = key;
        if (!_current.TryGetValue(key, out var previous))
        {
            _current.Add(key, presentation);
            _host.Stack.ShowToast(presentation);
            return;
        }

        presentation.Toast.ArrivalOrder = previous.Toast.ArrivalOrder;
        // Even a duplicate ShowAsync is a new arrival. UpdateAsync never reserves a slot.
        if (!_host.Plans.TryAdmit(presentation, out var matchingPlan))
        {
            return;
        }

        if (_host.MaxPendingToasts == 0 && matchingPlan is not null)
        {
            ReplaceWithoutWaiting(matchingPlan, key, previous, presentation);
            return;
        }

        _current[key] = presentation;
        if (matchingPlan is not null)
        {
            var superseded = matchingPlan.IsAwaiting(previous);
            var planned = matchingPlan.Remove(previous);
            if (!superseded)
            {
                (_replacements ??= []).Add(key, (previous, planned));
            }

            _host.Plans.SubmitPlan(matchingPlan, presentation, superseded ? previous : null);
            return;
        }

        var plan = _host.Plans.Scheduler;
        if (plan is not null && plan.Contains(previous))
        {
            var services = _host.Services;
            var policy = plan.Policy;
            TransferToStack(plan, previous);
            previous.Dismiss(OverlayDismissal.Replaced);
            if (!presentation.CanMount(_host, services))
            {
                return;
            }

            if (!ReferenceEquals(plan.Policy, _host.ToastStackPolicy as IToastPlanPolicy))
            {
                _host.Stack.Enqueue(presentation);
                _host.Plans.ChangeToastPolicy(throwOnInvalidOrder: false);
                return;
            }

            if (!ReferenceEquals(policy, plan.Policy) && !_host.Plans.TryClassifyToast(presentation, out matchingPlan))
            {
                return;
            }

            if (matchingPlan is not null)
            {
                plan.Submit(presentation);
                return;
            }

            _host.Stack.QueueOrShowToast(presentation);
            plan.Schedule();
            return;
        }

        _host.Stack.Replace(previous, presentation);
    }

    private void ReplaceWithoutWaiting(ToastPlanScheduler plan, ToastKey key,
        OverlayPresentation previous, OverlayPresentation replacement)
    {
        // Both entries use the same arrival ID. Keep the original visible until the plan admits its replacement.
        var policy = plan.Policy;
        var wasPlanned = plan.Remove(previous);
        _host.Plans.SubmitPlan(plan, replacement);
        if (!replacement.IsClosed && _host.Stack.Toasts.Contains(replacement))
        {
            _current[key] = replacement;
            previous.Dismiss(OverlayDismissal.Replaced);
        }
        else if (wasPlanned && !previous.IsClosed && ReferenceEquals(policy, plan.Policy) && !plan.Contains(previous))
        {
            plan.Add(previous);
            plan.Schedule();
        }
    }

    internal bool IsReplacing(OverlayPresentation toast) =>
        toast.Toast.Key is { } key && _replacements?.TryGetValue(key, out var item) == true &&
        ReferenceEquals(item.Original, toast);

    // Reclassification commits the current message. Cancellation and overflow roll it back instead.
    private bool TransferToStack(ToastPlanScheduler plan, OverlayPresentation toast)
    {
        if (!plan.Remove(toast))
        {
            return false;
        }

        if (toast.Toast.Key is { } key && _replacements?.Remove(key, out var item) == true)
        {
            item.Original.Dismiss(OverlayDismissal.Replaced);
        }

        return true;
    }

    internal void Remove(OverlayPresentation toast, ToastPlanScheduler? plan)
    {
        if (toast.Toast.Key is not { } key || !_current.TryGetValue(key, out var active) ||
            !ReferenceEquals(active, toast))
        {
            return;
        }

        if (_replacements?.Remove(key, out var item) == true && !item.Original.IsClosed)
        {
            _current[key] = item.Original;
            if (item.Planned)
            {
                plan!.Add(item.Original);
            }

            return;
        }

        _current.Remove(key);
    }

    internal void Commit(OverlayDismissal reason)
    {
        if (_replacements is not { Count: > 0 } replaced)
        {
            return;
        }

        // A removal handler may submit another replacement.
        _replacements = null;
        foreach (var item in replaced.Values)
        {
            item.Original.Dismiss(reason);
        }
    }
}

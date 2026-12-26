namespace AppShell.Avalonia.Overlays.Toasts.Stack;

using System.Runtime.ExceptionServices;
using global::Avalonia.Logging;
using global::Avalonia.Threading;
using global::AppShell.Avalonia.Overlays.Hosting;
using global::AppShell.Avalonia.Overlays.Toasts.Plans;

internal sealed class ToastOrdering
{
    internal const string InvalidToastOrder = "A toast policy must return each supplied toast exactly once.";
    private IToastStackPolicy _fallbackPolicy = ToastStackPolicies.InteractiveFirst;

    private readonly AppShellOverlayHost _host;

    internal ToastOrdering(AppShellOverlayHost host)
    {
        _host = host;
    }

    internal bool IsUpdating { get; private set; }
    internal bool IsInvalidated { get; private set; }

    internal void Invalidate() => IsInvalidated = true;

    internal void UpdateVisibleToasts(bool throwOnInvalidOrder = false, IToastStackPolicy? previous = null)
    {
        // A policy can be installed before there are enough items to evaluate its order.
        // A reentrant change can originate in an order callback that has not succeeded.
        if (previous is not null && !IsUpdating)
        {
            var active = _host.ToastStackPolicy;
            _fallbackPolicy = active is IToastOrderPolicy &&
                              !ReferenceEquals(active, ToastStackPolicies.InteractiveFirst) &&
                              !ReferenceEquals(active, ToastStackPolicies.Fifo)
                ? previous
                : ToastStackPolicies.InteractiveFirst;
        }

        if (_host.Stack.NotifyingToastCollection || IsUpdating)
        {
            IsInvalidated = true;
            Dispatcher.UIThread.Post(() => UpdateVisibleToasts());
            return;
        }

        var policy = _host.ToastStackPolicy;
        IsUpdating = true;
        IsInvalidated = false;
        try
        {
            ReconcileVisibleToasts();
            if (!IsInvalidated)
            {
                ReconcilePlannedToasts();
            }

            if (!IsInvalidated)
            {
                _host.Plans.TrimWaiting();
            }
        }
        catch (InvalidToastOrderException error)
        {
            if (ReferenceEquals(_host.ToastStackPolicy, policy))
            {
                _host.SetCurrentValue(AppShellOverlayHost.ToastStackPolicyProperty, _fallbackPolicy);
                // Never restore the failing policy if the fallback also rejects this queue.
                _fallbackPolicy = ToastStackPolicies.InteractiveFirst;
            }

            var failure = error.InnerException ?? error;
            if (throwOnInvalidOrder)
            {
                ExceptionDispatchInfo.Throw(failure);
            }

            Logger.TryGet(LogEventLevel.Error, LogArea.Control)?.Log(_host, ToastPlanScheduler.PolicyFailure, failure);
        }
        finally
        {
            IsUpdating = false;
        }
    }

    private void ReconcileVisibleToasts()
    {
        var excessInteractive = _host.MaxVisibleInteractiveToasts is { } limit
            ? _host.Stack.Toasts.Count(static toast => toast.Toast.IsInteractive) - limit
            : 0;
        if (excessInteractive <= 0 && _host.Stack.Toasts.Count <= _host.Stack.VisibleToastLimit &&
            (_host.Stack.Pending.Count == 0 || _host.Stack.VisibleToastLimit == 0))
        {
            return;
        }

        var policy = _host.Plans.OrderingPolicy;
        var ordered = OrderToastStack(policy);
        if (ordered is null)
        {
            return;
        }

        TrimVisibleToasts(ordered, excessInteractive, interactiveOnly: true);
        TrimVisibleToasts(ordered, _host.Stack.Toasts.Count - _host.Stack.VisibleToastLimit, interactiveOnly: false);

        while (!IsInvalidated && _host.Stack.Pending.Count > 0 && _host.Stack.VisibleToastLimit > 0)
        {
            var next = FindNextPendingToast(ordered, policy, out var displaced);
            if (next < 0 || IsInvalidated)
            {
                return;
            }

            if (displaced >= 0)
            {
                RequeueVisibleToast(ordered, displaced);
            }

            var pending = ordered[next].PendingNode!;
            if (IsInvalidated || !_host.Stack.TryDequeue(pending))
            {
                return;
            }

            ordered[next].PendingNode = null;
            ordered[next].IsVisible = true;
            _host.Stack.AddVisibleToast(pending.Value);
        }
    }

    private OrderedToast[]? OrderToastStack(IToastOrderPolicy policy)
    {
        var count = _host.Stack.Toasts.Count + _host.Stack.Pending.Count;
        var byArrival = new Dictionary<long, OrderedToast>(count);
        var items = new ToastStackItem[count];
        var index = 0;
        foreach (var toast in _host.Stack.Toasts)
        {
            Capture(toast, null);
        }

        for (var pending = _host.Stack.FirstPending; pending is not null; pending = pending.Next)
        {
            Capture(pending.Value, pending);
        }

        try
        {
            var policyOrder = policy.Order(Array.AsReadOnly(items));
            if (IsInvalidated)
            {
                return null;
            }

            if (policyOrder is null)
            {
                throw new InvalidToastOrderException();
            }

            var ordered = new OrderedToast[count];
            index = 0;
            foreach (var item in policyOrder)
            {
                if (IsInvalidated)
                {
                    return null;
                }

                if (!byArrival.Remove(item.ArrivalOrder, out var original))
                {
                    throw new InvalidToastOrderException();
                }

                ordered[index++] = original;
            }

            if (IsInvalidated)
            {
                return null;
            }

            if (index != count)
            {
                throw new InvalidToastOrderException();
            }

            return ordered;
        }
        catch (Exception error) when (error is not InvalidToastOrderException)
        {
            throw new InvalidToastOrderException(error);
        }

        void Capture(OverlayPresentation presentation, LinkedListNode<OverlayPresentation>? pending)
        {
            var item = ToastPlanScheduler.Describe(presentation);
            items[index++] = item;
            byArrival.Add(item.ArrivalOrder, new OrderedToast(presentation, item, pending, pending is null));
        }
    }

    private void TrimVisibleToasts(OrderedToast[] ordered, int excess, bool interactiveOnly)
    {
        for (var index = ordered.Length - 1; index >= 0 && excess > 0 && !IsInvalidated; index--)
        {
            var toast = ordered[index];
            if (toast.IsVisible && (!interactiveOnly || toast.Item.IsInteractive))
            {
                RequeueVisibleToast(ordered, index);
                excess--;
            }
        }
    }

    private void RequeueVisibleToast(OrderedToast[] ordered, int index)
    {
        var presentation = ordered[index].Presentation;
        ordered[index].IsVisible = false;
        if (_host.Plans.Scheduler?.Contains(presentation) != true)
        {
            ordered[index].PendingNode = _host.Stack.Enqueue(presentation);
        }

        _host.Stack.HideVisibleToast(presentation);
    }

    private int FindNextPendingToast(OrderedToast[] ordered, IToastOrderPolicy policy, out int displaced)
    {
        var hasSlot = _host.Stack.Toasts.Count < _host.Stack.VisibleToastLimit;
        var hasInteractiveSlot = _host.Stack.HasInteractiveToastSlot;

        for (var index = 0; index < ordered.Length && !IsInvalidated; index++)
        {
            var candidate = ordered[index];
            if (candidate.PendingNode is null)
            {
                continue;
            }

            var needsInteractiveSlot = candidate.Item.IsInteractive && !hasInteractiveSlot;
            if (hasSlot && !needsInteractiveSlot)
            {
                displaced = -1;
                return index;
            }

            displaced = FindPreemptableToast(ordered, policy, index, needsInteractiveSlot);
            if (displaced >= 0)
            {
                return index;
            }
        }

        displaced = -1;
        return -1;
    }

    private int FindPreemptableToast(OrderedToast[] ordered, IToastOrderPolicy policy, int incoming,
        bool interactiveOnly)
    {
        for (var index = ordered.Length - 1; index > incoming && !IsInvalidated; index--)
        {
            var visible = ordered[index];
            if (visible.IsVisible && (!interactiveOnly || visible.Item.IsInteractive) &&
                CanPreempt(policy, ordered[incoming].Item, visible.Item))
            {
                return index;
            }
        }

        return -1;
    }

    private static bool CanPreempt(IToastOrderPolicy policy, ToastStackItem incoming, ToastStackItem visible)
    {
        try
        {
            return policy.CanPreempt(incoming, visible);
        }
        catch (Exception error)
        {
            throw new InvalidToastOrderException(error);
        }
    }

    internal bool FitsQueue(ToastPlanScheduler plan, List<OverlayPresentation> approved, int dismissed)
    {
        var excess = plan.Count - dismissed - (_host.MaxPendingToasts - _host.Stack.Pending.Count);
        if (excess <= 0)
        {
            return true;
        }

        var (visible, slots, interactiveSlots) = SelectVisible(plan, approved, null);
        excess -= visible;
        if (excess > 0)
        {
            // A regular toast can fill a slot freed by this plan, subject to the same input quota.
            foreach (var toast in _host.Stack.Pending)
            {
                if (_host.Stack.Keyed?.IsReplacing(toast) != true)
                {
                    if (slots <= 0 || toast.Toast.IsInteractive && interactiveSlots <= 0)
                    {
                        continue;
                    }

                    slots--;
                    if (toast.Toast.IsInteractive)
                    {
                        interactiveSlots--;
                    }
                }

                if (--excess == 0)
                {
                    return true;
                }
            }
        }

        return excess <= 0;
    }

    private (int Visible, int Slots, int InteractiveSlots) SelectVisible(ToastPlanScheduler plan,
        IReadOnlyList<OverlayPresentation> approved, List<OverlayPresentation>? target)
    {
        var slots = _host.Stack.VisibleToastLimit;
        var interactiveSlots = _host.MaxVisibleInteractiveToasts ?? int.MaxValue;
        foreach (var toast in _host.Stack.Toasts)
        {
            if (!plan.Contains(toast) && (target is not null || _host.Stack.Keyed?.IsReplacing(toast) != true))
            {
                slots--;
                if (toast.Toast.IsInteractive)
                {
                    interactiveSlots--;
                }
            }
        }

        var count = 0;
        for (var index = 0; index < approved.Count && count < slots; index++)
        {
            var toast = approved[index];
            if (toast.IsClosed || (toast.Toast.IsInteractive && interactiveSlots <= 0))
            {
                continue;
            }

            target?.Add(toast);
            count++;
            if (toast.Toast.IsInteractive)
            {
                interactiveSlots--;
            }
        }

        return (count, slots - count, interactiveSlots);
    }

    private void ReconcilePlannedToasts()
    {
        if (_host.Plans.Scheduler is not { HasPlan: true, Policy: { } policy } plan ||
            !ReferenceEquals(policy, _host.ToastStackPolicy))
        {
            return;
        }

        var target = new List<OverlayPresentation>(Math.Min(plan.Approved.Count, _host.Stack.VisibleToastLimit));
        SelectVisible(plan, plan.Approved, target);
        var hidden = false;
        for (var index = _host.Stack.Toasts.Count - 1; index >= 0 && !IsInvalidated; index--)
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
            if (IsInvalidated)
            {
                return;
            }

            if (!_host.Stack.Toasts.Contains(toast))
            {
                _host.Stack.AddVisibleToast(toast, plan.DefaultDuration);
            }
        }

        var next = 0;
        for (var index = 0;
             index < _host.Stack.Toasts.Count && next < target.Count && !IsInvalidated;
             index++)
        {
            if (plan.Contains(_host.Stack.Toasts[index]))
            {
                _host.Stack.MovePlannedToast(target[next++], index);
            }
        }

        if (hidden && !IsInvalidated && _host.Stack.Pending.Count > 0)
        {
            ReconcileVisibleToasts();
        }
    }
}

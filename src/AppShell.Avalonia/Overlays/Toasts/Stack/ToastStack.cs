namespace AppShell.Avalonia.Overlays.Toasts.Stack;

using System.Collections.ObjectModel;
using global::Avalonia.Automation;
using global::Avalonia.Automation.Peers;
using global::Avalonia.Controls;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Overlays.Hosting;
using global::AppShell.Avalonia.Overlays.Results;
using global::AppShell.Avalonia.Overlays.Toasts.Plans;

internal sealed class ToastStack
{
    private readonly ObservableCollection<OverlayPresentation> _toasts = [];
    private readonly ObservableCollection<OverlayPresentation> _cornerToasts = [];
    private readonly ObservableCollection<OverlayPresentation> _positionedToasts = [];
    private readonly LinkedList<OverlayPresentation> _pending = new();
    private readonly Dictionary<ToastKey, OverlayPresentation> _keyedToasts = [];
    internal bool NotifyingToastCollection { get; private set; }
    private long _nextToastArrivalOrder;

    private readonly AppShellOverlayHost _host;

    internal ToastStack(AppShellOverlayHost host)
    {
        _host = host;
        Toasts = new ReadOnlyObservableCollection<OverlayPresentation>(_toasts);
        CornerToasts = new ReadOnlyObservableCollection<OverlayPresentation>(_cornerToasts);
        PositionedToasts = new ReadOnlyObservableCollection<OverlayPresentation>(_positionedToasts);
    }

    internal ReadOnlyObservableCollection<OverlayPresentation> Toasts { get; }
    internal ReadOnlyObservableCollection<OverlayPresentation> CornerToasts { get; }
    internal ReadOnlyObservableCollection<OverlayPresentation> PositionedToasts { get; }
    internal IReadOnlyCollection<OverlayPresentation> Pending => _pending;
    internal LinkedListNode<OverlayPresentation>? FirstPending => _pending.First;

    internal LinkedListNode<OverlayPresentation> Enqueue(OverlayPresentation toast) => _pending.AddLast(toast);

    internal void RemovePending(OverlayPresentation toast) => _pending.Remove(toast);

    internal bool TryDequeue(LinkedListNode<OverlayPresentation> node)
    {
        if (node.List != _pending)
        {
            return false;
        }

        _pending.Remove(node);
        return true;
    }

    internal int VisibleToastLimit => _host.MaxVisibleToasts ?? int.MaxValue;

    internal bool HasInteractiveToastSlot => _host.MaxVisibleInteractiveToasts is not { } limit ||
                                             _toasts.Count(static toast => toast.IsBackDismissible) < limit;

    internal void ShowToast(OverlayPresentation presentation, bool isInteractive = false)
    {
        presentation.IsBackDismissible = isInteractive;
        presentation.ToastArrivalOrder = _nextToastArrivalOrder++;
        if (!TryAdmit(presentation, out var plan))
        {
            return;
        }

        if (plan is not null)
        {
            SubmitPlan(plan, presentation);
        }
        else
        {
            QueueOrShowToast(presentation);
        }
    }

    private bool TryAdmit(OverlayPresentation toast, out ToastPlanScheduler? matching)
    {
        matching = null;
        if (!QueueIsFull(toast))
        {
            if (_host.Plans.Scheduler?.Policy is null)
            {
                return true;
            }

            if (!_host.Plans.TryClassifyToast(toast, out matching))
            {
                return false;
            }

            // The application's filter may have enqueued another toast.
            if (!QueueIsFull(toast) &&
                (_host.MaxPendingToasts > 0 || matching?.Policy?.Execution != ToastStackExecution.Background))
            {
                return true;
            }
        }

        toast.Dismiss(OverlayDismissal.QueueFull);
        return false;
    }

    private void SubmitPlan(ToastPlanScheduler plan, OverlayPresentation toast)
    {
        plan.Add(toast);
        plan.Schedule();
        // A policy can change during Decide and move the request to another queue.
        if (_host.MaxPendingToasts == 0 && !toast.IsClosed && !_toasts.Contains(toast))
        {
            toast.Dismiss(OverlayDismissal.QueueFull);
        }
    }

    private bool QueueIsFull(OverlayPresentation incoming)
    {
        var limit = _host.MaxPendingToasts;
        var waiting = _pending.Count;
        if (_host.Plans.Scheduler is { Count: > 0 } plan)
        {
            waiting += plan.Count;
            if (waiting >= limit)
            {
                foreach (var visible in _toasts)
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

        return waiting != 0 || _toasts.Count >= VisibleToastLimit || NotifyingToastCollection ||
               _host.Ordering.IsUpdating || incoming.IsBackDismissible && !HasInteractiveToastSlot;
    }

    private void QueueOrShowToast(OverlayPresentation presentation)
    {
        if (_host.Plans.Scheduler is { } plan &&
            !ReferenceEquals(plan.Policy, _host.ToastStackPolicy as IToastPlanPolicy))
        {
            _pending.AddLast(presentation);
            _host.Plans.ChangeToastPolicy(throwOnInvalidOrder: false);
            return;
        }

        var canUpdateImmediately = !NotifyingToastCollection && !_host.Ordering.IsUpdating;
        var visibleLimit = VisibleToastLimit;
        if (canUpdateImmediately && _pending.Count == 0 && _toasts.Count < visibleLimit &&
            (!presentation.IsBackDismissible || HasInteractiveToastSlot))
        {
            AddVisibleToast(presentation);
            return;
        }

        _pending.AddLast(presentation);
        if (!canUpdateImmediately || _host.Ordering.IsInvalidated || _toasts.Count != visibleLimit ||
            RequiresReconciliationWhenFull(presentation))
        {
            _host.Ordering.UpdateVisibleToasts();
        }
    }

    private bool RequiresReconciliationWhenFull(OverlayPresentation incoming)
    {
        var policy = _host.Plans.OrderingPolicy;

        // FIFO never displaces a toast. An ordinary arrival cannot change the
        // interactive-first policy's choice of which interactive toast to show.
        return !ReferenceEquals(policy, ToastStackPolicies.Fifo) &&
               (incoming.IsBackDismissible || !ReferenceEquals(policy, ToastStackPolicies.InteractiveFirst));
    }

    internal bool UpdateToast(ToastKey key, string message, TimeSpan? duration, double? progress)
    {
        if (!_keyedToasts.TryGetValue(key, out var presentation) || presentation.IsClosed)
        {
            return false;
        }

        if (duration is { } remaining)
        {
            presentation.ToastLifetime?.Reset(remaining, _toasts.Contains(presentation));
        }

        presentation.UpdateToastContent(message, progress);
        return true;
    }

    internal void ShowToast(OverlayPresentation presentation, ToastKey key)
    {
        presentation.ToastKey = key;
        if (!_keyedToasts.TryGetValue(key, out var previous))
        {
            _keyedToasts.Add(key, presentation);
            ShowToast(presentation);
            return;
        }

        presentation.ToastArrivalOrder = previous.ToastArrivalOrder;
        // Even a duplicate ShowAsync is a new arrival. UpdateAsync never reserves a slot.
        if (!TryAdmit(presentation, out var matchingPlan))
        {
            return;
        }

        if (_host.MaxPendingToasts == 0 && matchingPlan is not null)
        {
            ReplaceWithoutWaiting(matchingPlan, key, previous, presentation);
            return;
        }

        var plan = _host.Plans.Scheduler;
        _keyedToasts[key] = presentation;
        if (plan is not null && (matchingPlan is not null || plan.Contains(previous)))
        {
            var services = _host.Services;
            var policy = plan.Policy;
            plan.Remove(previous);
            previous.Dismiss(OverlayDismissal.Replaced);
            if (!_host.Plans.CanAdmitToast(presentation, services))
            {
                return;
            }

            if (!ReferenceEquals(plan.Policy, _host.ToastStackPolicy as IToastPlanPolicy))
            {
                _pending.AddLast(presentation);
                _host.Plans.ChangeToastPolicy(throwOnInvalidOrder: false);
                return;
            }

            if (!ReferenceEquals(policy, plan.Policy) && !_host.Plans.TryClassifyToast(presentation, out matchingPlan))
            {
                return;
            }

            if (matchingPlan is not null)
            {
                plan.Add(presentation);
            }
            else
            {
                QueueOrShowToast(presentation);
            }

            plan.Schedule();
            return;
        }

        if (_pending.Find(previous) is { } pending)
        {
            pending.Value = presentation;
            previous.Dismiss(OverlayDismissal.Replaced);
            _host.Ordering.UpdateVisibleToasts();
            return;
        }

        var index = _toasts.IndexOf(previous);
        if (index < 0)
        {
            QueueOrShowToast(presentation);
            return;
        }

        try
        {
            ChangeToasts(() =>
            {
                _toasts[index] = presentation;
                var previousView = ToastViewFor(previous);
                var currentView = ToastViewFor(presentation);
                if (ReferenceEquals(previousView, currentView))
                {
                    currentView[previousView.IndexOf(previous)] = presentation;
                }
                else
                {
                    previousView.Remove(previous);
                    var viewIndex = _toasts.Take(index)
                        .Count(toast => ReferenceEquals(ToastViewFor(toast), currentView));
                    currentView.Insert(viewIndex, presentation);
                }
            });
        }
        finally
        {
            previous.Dismiss(OverlayDismissal.Replaced);
        }

        ToastBecameVisible(presentation);
        _host.Ordering.UpdateVisibleToasts();
    }

    private void ReplaceWithoutWaiting(ToastPlanScheduler plan, ToastKey key,
        OverlayPresentation previous, OverlayPresentation replacement)
    {
        // Both entries use the same arrival ID. Keep the original visible until the plan admits its replacement.
        var policy = plan.Policy;
        var wasPlanned = plan.Remove(previous);
        SubmitPlan(plan, replacement);
        if (!replacement.IsClosed && _toasts.Contains(replacement))
        {
            _keyedToasts[key] = replacement;
            previous.Dismiss(OverlayDismissal.Replaced);
        }
        else if (wasPlanned && !previous.IsClosed && ReferenceEquals(policy, plan.Policy) && !plan.Contains(previous))
        {
            plan.Add(previous);
            plan.Schedule();
        }
    }

    internal void AddVisibleToast(OverlayPresentation presentation, TimeSpan? policyDefaultDuration = null)
    {
        ChangeToasts(() =>
        {
            _toasts.Add(presentation);
            ToastViewFor(presentation).Add(presentation);
        });
        ToastBecameVisible(presentation, policyDefaultDuration);
    }

    private void ToastBecameVisible(OverlayPresentation presentation, TimeSpan? policyDefaultDuration = null)
    {
        presentation.ToastLifetime?.Resume(policyDefaultDuration);
        if (presentation.IsBackDismissible)
        {
            _host.Services?.NotifyChanged();
        }

        AnnounceToast(presentation);
    }

    internal void HideVisibleToast(OverlayPresentation presentation)
    {
        presentation.ToastLifetime?.Pause();
        ChangeToasts(() =>
        {
            _toasts.Remove(presentation);
            ToastViewFor(presentation).Remove(presentation);
        });

        if (presentation.IsBackDismissible)
        {
            _host.Services?.NotifyChanged();
        }
    }

    private ObservableCollection<OverlayPresentation> ToastViewFor(OverlayPresentation presentation) =>
        presentation.HasToastPosition ? _positionedToasts : _cornerToasts;

    private void AnnounceToast(OverlayPresentation presentation)
    {
        Dispatcher.UIThread.Post(() =>
        {
            if (presentation.Content is string message && _toasts.Contains(presentation) &&
                _host.GetVisualDescendants().OfType<ItemsControl>()
                    .FirstOrDefault(control => (ReferenceEquals(control.ItemsSource, _host.Toasts) ||
                                                ReferenceEquals(control.ItemsSource,
                                                    presentation.HasToastPosition
                                                        ? _host.PositionedToasts
                                                        : _host.CornerToasts)) &&
                                               control.IsEffectivelyVisible &&
                                               AutomationProperties.GetLiveSetting(control) !=
                                               AutomationLiveSetting.Off) is { } presenter)
            {
                var previous = AutomationProperties.GetName(presenter);
                AutomationProperties.SetName(presenter, message);
                ControlAutomationPeer.CreatePeerForElement(presenter)?
                    .RaisePropertyChangedEvent(AutomationElementIdentifiers.NameProperty, previous, message);
            }
        }, DispatcherPriority.Loaded);
    }

    internal void RemoveToast(OverlayPresentation presentation)
    {
        if (NotifyingToastCollection || _host.Ordering.IsUpdating)
        {
            _host.Ordering.Invalidate();
            if (presentation.IsBackDismissible && _toasts.Contains(presentation))
            {
                presentation.IsBackDismissible = false;
                _host.Services?.NotifyChanged();
            }

            Dispatcher.UIThread.Post(() =>
            {
                RemoveToast(presentation);
                _host.Ordering.UpdateVisibleToasts();
            });
            return;
        }

        if (presentation.ToastKey is { } key &&
            _keyedToasts.TryGetValue(key, out var current) && ReferenceEquals(current, presentation))
        {
            _keyedToasts.Remove(key);
        }

        var plan = _host.Plans.Scheduler;
        var removedFromPlan = plan?.Remove(presentation) == true;
        _pending.Remove(presentation);
        if (_toasts.Contains(presentation))
        {
            HideVisibleToast(presentation);
            _host.Ordering.UpdateVisibleToasts();
        }

        if (removedFromPlan)
        {
            plan!.Schedule();
        }
    }

    private void ChangeToasts(Action change)
    {
        NotifyingToastCollection = true;
        try
        {
            change();
        }
        finally
        {
            NotifyingToastCollection = false;
        }
    }

    internal void MovePlannedToast(OverlayPresentation toast, int index)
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

    internal void CloseToasts()
    {
        var pendingToasts = _pending.ToArray();
        _pending.Clear();
        if (_host.Plans.Scheduler is { } plan)
        {
            foreach (var toast in plan.Reset(plan.Policy))
            {
                if (!_toasts.Contains(toast))
                {
                    toast.Dismiss(OverlayDismissal.HostClosed);
                }
            }
        }

        foreach (var toast in pendingToasts)
        {
            toast.Dismiss(OverlayDismissal.HostClosed);
        }

        foreach (var toast in _toasts.ToArray())
        {
            toast.Dismiss(OverlayDismissal.HostClosed);
        }
    }
}

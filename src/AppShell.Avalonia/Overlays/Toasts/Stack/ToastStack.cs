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
    private readonly HashSet<OverlayPresentation> _exiting = [];
    private readonly LinkedList<OverlayPresentation> _pending = new();
    internal KeyedToasts? Keyed { get; private set; }
    internal bool NotifyingToastCollection { get; private set; }
    private long _nextToastArrivalOrder;

    private readonly AppShellOverlayHost _host;

    internal ToastStack(AppShellOverlayHost host)
    {
        _host = host;
        Toasts = new ToastCollectionView(_toasts);
        CornerToasts = new ToastCollectionView(_cornerToasts);
        PositionedToasts = new ToastCollectionView(_positionedToasts);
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
                                             _toasts.Count(static toast => toast.Toast.IsInteractive) < limit;

    internal void ShowToast(OverlayPresentation presentation, bool isInteractive = false)
    {
        presentation.Toast.IsInteractive = isInteractive;
        presentation.Toast.ArrivalOrder = _nextToastArrivalOrder++;
        if (!_host.Plans.TryAdmit(presentation, out var plan))
        {
            return;
        }

        if (plan is not null)
        {
            _host.Plans.SubmitPlan(plan, presentation);
        }
        else
        {
            QueueOrShowToast(presentation);
        }
    }

    internal void QueueOrShowToast(OverlayPresentation presentation)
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
            (!presentation.Toast.IsInteractive || HasInteractiveToastSlot))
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
               (incoming.Toast.IsInteractive || !ReferenceEquals(policy, ToastStackPolicies.InteractiveFirst));
    }

    internal void ShowToast(OverlayPresentation presentation, ToastKey key) =>
        (Keyed ??= new KeyedToasts(_host)).ShowToast(presentation, key);

    internal void Replace(OverlayPresentation previous, OverlayPresentation presentation)
    {
        if (_pending.Find(previous) is { } pending)
        {
            pending.Value = presentation;
            previous.Dismiss(OverlayDismissal.Replaced);
            _host.Ordering.UpdateVisibleToasts();
            return;
        }

        FinishExits();
        _host.Motion.Stop(previous);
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

    internal void AddVisibleToast(OverlayPresentation presentation, TimeSpan? policyDefaultDuration = null)
    {
        FinishExits();
        ChangeToasts(() =>
        {
            _toasts.Add(presentation);
            ToastViewFor(presentation).Add(presentation);
        });
        ToastBecameVisible(presentation, policyDefaultDuration);
    }

    private void ToastBecameVisible(OverlayPresentation presentation, TimeSpan? policyDefaultDuration = null)
    {
        presentation.Toast.Lifetime?.Show(policyDefaultDuration);
        if (presentation.Toast.IsInteractive)
        {
            _host.Services?.NotifyChanged();
        }

        AnnounceToast(presentation);
    }

    internal void HideVisibleToast(OverlayPresentation presentation)
    {
        presentation.Toast.Lifetime?.Hide();
        ChangeToasts(() => _toasts.Remove(presentation));
        // A preempted toast may immediately return. Keep only closed surfaces for decoration.
        if (presentation.IsClosed)
        {
            _exiting.Add(presentation);
            if (!_host.Motion.Exit(presentation, () => RemoveSurface(presentation)))
            {
                RemoveSurface(presentation);
            }
        }
        else
        {
            _host.Motion.Stop(presentation);
            RemoveSurface(presentation);
        }

        if (presentation.Toast.IsInteractive)
        {
            _host.Services?.NotifyChanged();
        }
    }

    private void RemoveSurface(OverlayPresentation presentation)
    {
        _exiting.Remove(presentation);
        ChangeToasts(() => ToastViewFor(presentation).Remove(presentation));
    }

    private void FinishExits()
    {
        if (_exiting.Count > 0)
        {
            foreach (var toast in _exiting.ToArray())
            {
                _host.Motion.Stop(toast);
            }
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
            if (presentation.Toast.IsInteractive && _toasts.Contains(presentation))
            {
                presentation.Toast.IsInteractive = false;
                _host.Services?.NotifyChanged();
            }

            Dispatcher.UIThread.Post(() =>
            {
                RemoveToast(presentation);
                _host.Ordering.UpdateVisibleToasts();
            });
            return;
        }

        var plan = _host.Plans.Scheduler;
        var removedFromPlan = plan?.Remove(presentation) == true;
        Keyed?.Remove(presentation, plan);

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
            foreach (var toast in plan.Reset(plan.Policy, plan.DefaultDuration, OverlayDismissal.HostClosed))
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

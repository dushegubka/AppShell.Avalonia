namespace AppShell.Avalonia.Navigation.Session;

using System.Runtime.CompilerServices;
using Events;
using Pages;
using global::Avalonia;
using Sections;
using global::Avalonia.Controls;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Controls.Sections;

/// <summary>Reuses the native event handlers as the active stack changes.</summary>
internal sealed class ActiveStackObserver
{
    private readonly NavigationContext _session;
    private Page? _observedPage;
    private readonly EventHandler<AvaloniaPropertyChangedEventArgs> _propertyChanged;
    private readonly EventHandler<NavigationEventArgs> _stackChanged;
    private readonly EventHandler<PageInsertedEventArgs> _inserted;
    private readonly EventHandler<PageRemovedEventArgs> _removed;
    private readonly EventHandler<ModalPushedEventArgs> _modalPushed;
    private readonly EventHandler<ModalPoppedEventArgs> _modalPopped;

    internal ActiveStackObserver(NavigationContext session)
    {
        _session = session;
        _propertyChanged = OnPropertyChanged;
        _stackChanged = OnStackChanged;
        _inserted = OnStackChanged;
        _removed = OnStackChanged;
        _modalPushed = OnStackChanged;
        _modalPopped = OnStackChanged;
    }

    private ConditionalWeakTable<NavigationPage, ForwardHistory>? _histories;
    internal ForwardHistory? History { get; private set; }

    internal NavigationPage? Current { get; private set; }

    internal void UpdateSelection()
    {
        var section = _session.AttachedShell is null ? null : _session.CurrentStack;
        _session.EventTracker?.UpdateSections(_session.AttachedShell);
        var oldSection = Current;
        var sectionChanged = !ReferenceEquals(section, oldSection);
        if (sectionChanged)
        {
            // Direct tab changes bypass the navigation queue, including tabs without an Id.
            if (_session.Region is null && !_session.Navigator.Sections.IsCommittingSelection)
            {
                _session.Navigator.BeginSelection();
            }

            Observe(section);
        }

        Publish(_session.IsDisposed);
        if (sectionChanged && ReferenceEquals(section, Current))
        {
            _session.EventTracker?.SelectionChanged(oldSection, section);
        }

        if (sectionChanged && _session.Region is null && _session.AttachedShell is not null &&
            oldSection is ShellSection { Retention: SectionRetention.ReleaseOnLeave } previous &&
            !ReferenceEquals(Current, previous))
        {
            _session.Roots.ReleaseOnLeave(previous);
        }

        if (sectionChanged && ReferenceEquals(section, Current) &&
            section is ShellSection { RootPageRequest: not null } selected && _session.Region is null)
        {
            _ = _session.Roots.EnsureSectionRootAsync(selected);
        }

        if (sectionChanged && (oldSection?.IsNavigating == true) != (Current?.IsNavigating == true))
        {
            _session.Regions?.RefreshForwardCommands();
        }
    }

    internal void Publish(bool duringCleanup)
    {
        var section = Current;
        // A replacement commits its new top before the native removal notifications.
        // Publish the final Back state once and leave individual events and lifetime tracking intact.
        if (_session.PendingRoot is { } root && section is { StackDepth: > 1, ModalStack.Count: 0 } &&
            ReferenceEquals(section.Content, root))
        {
            return;
        }

        var page = NavigationContext.ActivePageOf(section);
        var previous = _observedPage;
        if (!ReferenceEquals(previous, page))
        {
            if (previous is not null)
            {
                previous.PropertyChanged -= _propertyChanged;
            }

            _observedPage = page;
            if (page is not null)
            {
                page.PropertyChanged += _propertyChanged;
            }
        }

        _session.Back.ObserveBackHandler(previous, page);
        _session.Regions?.Observe(page);
        if (_session.Region is null && !ReferenceEquals(previous, page))
        {
            _session.AttachedShell?.UpdateNavigationVisibility(page);
        }

        var content = page is ContentPage contentPage ? contentPage.Content : page;
        // A pop already guarantees Back availability. The actual request still runs the contextual command first.
        var canGoBack = section is { StackDepth: > 1 } or { ModalStack.Count: > 0 } ||
                        _session.CanDismissTop || _session.Regions?.CanGoBack == true ||
                        _session.Region?.CanClearRoot == true ||
                        section is ShellSection selected && _session.AttachedShell is { } host &&
                        _session.Navigator.Sections.CanReturnToPreviousSection(host, selected) ||
                        _session.Back.CanHandle;
        var sectionId = (section as ShellSection)?.Id;
        ShellPageInstanceId? pageId = page is null ? null : _session.Destinations.GetInstanceId(page);
        var failure = _session.Navigator.Publish(sectionId is null ? null : new ShellSectionId(sectionId), pageId,
            content, canGoBack);
        _session.Navigation.RefreshForwardCommand();
        _session.RefreshLifecycle(page);
        _session.Region?.Region.RefreshHistory();

        // Disposal and failed stack cleanup already have their own error reporting contracts.
        if (duringCleanup && failure is not null)
        {
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Throw(failure);
        }
    }

    private void Observe(NavigationPage? section)
    {
        if (Current is { } previous)
        {
            previous.PropertyChanged -= _propertyChanged;
            previous.Pushed -= _stackChanged;
            previous.Popped -= _stackChanged;
            previous.PoppedToRoot -= _stackChanged;
            previous.PageInserted -= _inserted;
            previous.PageRemoved -= _removed;
            previous.ModalPushed -= _modalPushed;
            previous.ModalPopped -= _modalPopped;
        }

        Current = section;
        UpdateHistory();
        if (section is null)
        {
            return;
        }

        section.PropertyChanged += _propertyChanged;
        section.Pushed += _stackChanged;
        section.Popped += _stackChanged;
        section.PoppedToRoot += _stackChanged;
        section.PageInserted += _inserted;
        section.PageRemoved += _removed;
        section.ModalPushed += _modalPushed;
        section.ModalPopped += _modalPopped;
    }

    internal void UpdateHistory()
    {
        if (Current is not { } stack)
        {
            History = null;
            return;
        }

        var limit = _session.Region is null && stack is ShellSection section
            ? section.ForwardLimit
            : _session.Navigation.ForwardLimit;
        if (limit == 0)
        {
            if (_histories is not null && _histories.TryGetValue(stack, out var previous))
            {
                previous.Disconnect(stack);
                _histories.Remove(stack);
            }

            History = null;
            return;
        }

        _histories ??= new();
        if (!_histories.TryGetValue(stack, out var history))
        {
            history = new ForwardHistory(_session);
            _histories.Add(stack, history);
            history.Connect(stack);
        }

        History = history;
        History.SetLimit(limit);
    }

    internal void ClearForward(NavigationPage stack)
    {
        if (_histories is not null && _histories.TryGetValue(stack, out var history))
        {
            history.Clear();
        }
    }

    internal void ForgetInactive(IReadOnlyList<ShellNavigationItem> items)
    {
        if (_histories is null)
        {
            return;
        }

        foreach (var (stack, history) in _histories)
        {
            if (!items.Any(item => ReferenceEquals(item.Section, stack)))
            {
                history.Disconnect(stack);
                _histories.Remove(stack);
            }
        }
    }

    internal void ClearHistories()
    {
        if (_histories is null)
        {
            return;
        }

        foreach (var (stack, history) in _histories)
        {
            history.Disconnect(stack);
        }

        _histories = null;
        History = null;
    }

    internal ForwardHistory? TakeHistory(NavigationPage previous)
    {
        if (_histories is not null && _histories.TryGetValue(previous, out var history))
        {
            history.Disconnect(previous);
            _histories.Remove(previous);
            return history;
        }

        return null;
    }

    internal void RestoreHistory(NavigationPage next, ForwardHistory? history)
    {
        if (history is not null)
        {
            _histories!.Add(next, history);
            history.Connect(next);
        }
    }

    private void OnStackChanged(object? sender, EventArgs args) => _session.Publish();

    private void OnPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs args)
    {
        if (ReferenceEquals(sender, _observedPage))
        {
            if (args.Property == AppShell.BackHandlerProperty ||
                sender is ContentPage && args.Property == ContentPage.ContentProperty)
            {
                _session.Publish();
            }
            else if (args.Property == AppShell.LifecycleProperty)
            {
                _session.RefreshLifecycle();
            }
            else if (_session.Region is null && (args.Property == AppShell.IsNavigationVisibleProperty ||
                                                 args.Property == AppShell.IsHeaderVisibleProperty ||
                                                 args.Property == AppShell.IsFooterVisibleProperty))
            {
                _session.AttachedShell?.UpdateNavigationVisibility(_observedPage);
            }

            return;
        }

        if (sender is not NavigationPage section || !ReferenceEquals(section, Current))
        {
            return;
        }

        if (args.Property == ShellSection.ForwardLimitProperty)
        {
            UpdateHistory();
            _session.Publish();
        }
        else if (args.Property == AppShell.LifecycleProperty)
        {
            _session.RefreshLifecycle();
        }
        else if (args.Property == NavigationPage.ContentProperty || args.Property == ShellSection.IdProperty)
        {
            _session.Publish();
        }
        else if (args.Property == NavigationPage.IsNavigatingProperty)
        {
            if (section.IsNavigating)
            {
                _session.Navigation.RefreshForwardCommand();
            }
            else
            {
                _session.Publish();
            }

            _session.Regions?.RefreshForwardCommands();
        }
        else if (args.Property == ShellSection.RootPageRequestProperty && section is ShellSection root &&
                 _session.AttachedShell is { } host)
        {
            _session.Roots.ReconcileOpeningRoots(host);
            _ = _session.Roots.EnsureSectionRootAsync(root);
        }
    }
}

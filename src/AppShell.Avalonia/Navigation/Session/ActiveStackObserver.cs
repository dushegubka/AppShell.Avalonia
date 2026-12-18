namespace AppShell.Avalonia.Navigation.Session;

using global::Avalonia;
using Sections;
using global::Avalonia.Controls;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Controls.Sections;

/// <summary>Reuses the native event handlers as the active stack changes.</summary>
internal sealed class ActiveStackObserver
{
    private readonly NavigationContext _session;
    private readonly EventHandler<AvaloniaPropertyChangedEventArgs> _propertyChanged;
    private readonly EventHandler<NavigationEventArgs> _stackChanged;
    private readonly EventHandler<PageInsertedEventArgs> _inserted;
    private readonly EventHandler<PageRemovedEventArgs> _removed;
    private readonly EventHandler<ModalPushedEventArgs> _modalPushed;
    private readonly EventHandler<ModalPoppedEventArgs> _modalPopped;

    internal ActiveStackObserver(NavigationContext session)
    {
        _session = session;
        _propertyChanged = OnSectionPropertyChanged;
        _stackChanged = OnStackChanged;
        _inserted = OnStackChanged;
        _removed = OnStackChanged;
        _modalPushed = OnStackChanged;
        _modalPopped = OnStackChanged;
    }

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

        if (sectionChanged && section is ShellSection { RootPageRequest: not null } selected && _session.Region is null)
        {
            _ = _session.Roots.EnsureSectionRootAsync(selected);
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
        _session.Back.ObserveBackHandler(page);
        _session.Regions?.Observe(page);
        if (_session.Region is null)
        {
            _session.AttachedShell?.ObserveNavigationVisibility(page);
        }

        var content = page is ContentPage contentPage ? contentPage.Content : page;
        // A pop already guarantees Back availability. The actual request still runs the contextual command first.
        var canGoBack = section is { StackDepth: > 1 } or { ModalStack.Count: > 0 } ||
                        _session.Overlays.CanDismissTop || _session.Regions?.CanGoBack == true ||
                        _session.Region?.CanClearRoot == true ||
                        section is ShellSection selected && _session.AttachedShell is { } host &&
                        _session.Navigator.Sections.CanReturnToPreviousSection(host, selected) ||
                        _session.Back.CanHandle;
        var sectionId = (section as ShellSection)?.Id;
        var failure = _session.Navigator.Publish(sectionId is null ? null : new ShellSectionId(sectionId), content,
            canGoBack);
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

    private void OnStackChanged(object? sender, EventArgs args) => _session.Publish();

    private void OnSectionPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs args)
    {
        if (sender is not NavigationPage section || !ReferenceEquals(section, Current))
        {
            return;
        }

        if (args.Property == AppShell.LifecycleProperty)
        {
            _session.RefreshLifecycle();
        }
        else if (args.Property == NavigationPage.ContentProperty || args.Property == ShellSection.IdProperty ||
                 args.Property == NavigationPage.IsNavigatingProperty && !section.IsNavigating)
        {
            _session.Publish();
        }
        else if (args.Property == ShellSection.RootPageRequestProperty && section is ShellSection root &&
                 _session.AttachedShell is { } host)
        {
            _session.Roots.ReconcileOpeningRoots(host);
            _ = _session.Roots.EnsureSectionRootAsync(root);
        }
    }
}

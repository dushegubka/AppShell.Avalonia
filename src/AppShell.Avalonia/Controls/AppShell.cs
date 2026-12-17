namespace AppShell.Avalonia.Controls;

using System.Collections.Specialized;
using System.Windows.Input;
using global::Avalonia;
using global::Avalonia.Automation.Peers;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Presenters;
using global::Avalonia.Controls.Templates;
using global::Avalonia.Data;
using global::Avalonia.Input;
using global::Avalonia.Interactivity;
using global::AppShell.Avalonia.Controls.Automation;
using global::AppShell.Avalonia.Controls.Commands;
using global::AppShell.Avalonia.Controls.Overflow;
using global::AppShell.Avalonia.Controls.Sections;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Regions;
using global::AppShell.Avalonia.Navigation.Guards;
using global::AppShell.Avalonia.Lifecycle;
using global::AppShell.Avalonia.Navigation.Session;
using global::AppShell.Avalonia.Overlays.Modals;

/// <summary>Hosts top-level pages and adapts tab placement to the width of the shell.</summary>
public sealed class AppShell : TabControl
{
    [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
    public static readonly DirectProperty<AppShell, TabPlacement> TabPlacementProperty =
        AvaloniaProperty.RegisterDirect<AppShell, TabPlacement>(nameof(TabPlacement),
            static shell => shell.TabPlacement,
            static (shell, value) => shell.TabPlacement = value);

    public static readonly StyledProperty<IDataTemplate?> SectionTemplateProperty =
        AvaloniaProperty.Register<AppShell, IDataTemplate?>(nameof(SectionTemplate));

    public static readonly StyledProperty<IDataTemplate?> NavigationItemTemplateProperty =
        AvaloniaProperty.Register<AppShell, IDataTemplate?>(nameof(NavigationItemTemplate));

    public static readonly StyledProperty<bool> HandleSystemBackProperty =
        AvaloniaProperty.Register<AppShell, bool>(nameof(HandleSystemBack), true);

    /// <summary>An optional command that can defer or reject navigation away from a page.</summary>
    public static readonly AttachedProperty<ICommand?> CanLeaveCommandProperty =
        AvaloniaProperty.RegisterAttached<AppShell, Page, ICommand?>("CanLeaveCommand");

    /// <summary>Handles Back on the active page while the command can execute.</summary>
    public static readonly AttachedProperty<ICommand?> BackHandlerProperty =
        AvaloniaProperty.RegisterAttached<AppShell, Page, ICommand?>("BackHandler");

    /// <summary>Whether the shell should show its section navigation while this page is active.</summary>
    public static readonly AttachedProperty<bool> IsNavigationVisibleProperty =
        AvaloniaProperty.RegisterAttached<AppShell, Page, bool>("IsNavigationVisible", true);

    /// <summary>Opt in to lifecycle operations on this page or section through an explicit binding.</summary>
    public static readonly AttachedProperty<ShellLifecycle?> LifecycleProperty =
        AvaloniaProperty.RegisterAttached<AppShell, Page, ShellLifecycle?>("Lifecycle");

    public static ShellLifecycle? GetLifecycle(Page page) => page.GetValue(LifecycleProperty);

    public static void SetLifecycle(Page page, ShellLifecycle? value) => page.SetValue(LifecycleProperty, value);

    public static readonly DirectProperty<AppShell, bool> IsNavigationEffectivelyVisibleProperty =
        AvaloniaProperty.RegisterDirect<AppShell, bool>(nameof(IsNavigationEffectivelyVisible),
            shell => shell.IsNavigationEffectivelyVisible, unsetValue: true);

    public static readonly DirectProperty<AppShell, ShellSection?> SelectedSectionProperty =
        AvaloniaProperty.RegisterDirect<AppShell, ShellSection?>(nameof(SelectedSection),
            shell => shell.SelectedSection);

    public static readonly DirectProperty<AppShell, object?> ActiveItemProperty =
        AvaloniaProperty.RegisterDirect<AppShell, object?>(nameof(ActiveItem), shell => shell.ActiveItem,
            (shell, item) => shell.ActiveItem = item, defaultBindingMode: BindingMode.TwoWay);

    public static readonly DirectProperty<AppShell, ICommand> SelectItemCommandProperty =
        AvaloniaProperty.RegisterDirect<AppShell, ICommand>(nameof(SelectItemCommand),
            shell => shell.SelectItemCommand);

    public static readonly DirectProperty<AppShell, ICommand> BackCommandProperty =
        AvaloniaProperty.RegisterDirect<AppShell, ICommand>(nameof(BackCommand), shell => shell.BackCommand);

    public static readonly DirectProperty<AppShell, IReadOnlyList<ShellNavigationItem>> NavigationItemsProperty =
        AvaloniaProperty.RegisterDirect<AppShell, IReadOnlyList<ShellNavigationItem>>(
            nameof(NavigationItems), shell => shell.NavigationItems);

    public static readonly StyledProperty<AppShellSession?> SessionProperty =
        AvaloniaProperty.Register<AppShell, AppShellSession?>(nameof(Session));

    public static readonly StyledProperty<bool> IsAdaptiveProperty =
        AvaloniaProperty.Register<AppShell, bool>(nameof(IsAdaptive), true);

    public static readonly StyledProperty<double> WideLayoutMinWidthProperty =
        AvaloniaProperty.Register<AppShell, double>(nameof(WideLayoutMinWidth), 800,
            validate: width => double.IsFinite(width) && width > 0);

    private static readonly DirectProperty<AppShell, Dock> _fallbackTabStripPlacementProperty =
        AvaloniaProperty.RegisterDirect<AppShell, Dock>(nameof(FallbackTabStripPlacement),
            static shell => shell.FallbackTabStripPlacement);

    private AppShellSession? _defaultSession;
    private readonly EventHandler<AvaloniaPropertyChangedEventArgs> _currentPageChanged;
    private readonly SelectionCommand _selectionCommand;
    private readonly NavigationBackCommand _backCommand;
    private Dock _fallbackTabStripPlacement = Dock.Top;
    private ShellSection? _selectedSection;
    private Page? _visibilityPage;
    private bool _isNavigationEffectivelyVisible = true;
    private IReadOnlyList<ShellNavigationItem> _navigationItems = [];
    internal NavigationContext? AttachedSession { get; private set; }
    private NavigationContext? _detachedSession;
    private TopLevel? _backHost;

    private SectionTabs Tabs { get; }
    internal SectionSelection Sections { get; }

    public static bool GetIsNavigationVisible(Page page) => page.GetValue(IsNavigationVisibleProperty);

    public static void SetIsNavigationVisible(Page page, bool value) =>
        page.SetValue(IsNavigationVisibleProperty, value);

    public static ICommand? GetBackHandler(Page page) => page.GetValue(BackHandlerProperty);

    public static void SetBackHandler(Page page, ICommand? value) => page.SetValue(BackHandlerProperty, value);

    public ModalOptions Dialogs
    {
        get => field ??= new ModalOptions { DismissOn = ModalOptions.DialogDefaults };
        set
        {
            field = value ?? throw new ArgumentNullException(nameof(value));
            AttachedSession?.Overlays.RefreshDismissal();
        }
    }

    public ModalOptions BottomSheets
    {
        get => field ??= new ModalOptions();
        set
        {
            field = value ?? throw new ArgumentNullException(nameof(value));
            AttachedSession?.Overlays.RefreshDismissal();
        }
    }

    public ModalOptions Popups
    {
        get => field ??= new ModalOptions();
        set
        {
            field = value ?? throw new ArgumentNullException(nameof(value));
            AttachedSession?.Overlays.RefreshDismissal();
        }
    }

    public event EventHandler<Exception>? NavigationFailed;

    /// <summary>Binds a native navigation stack to a region owned by its containing page.</summary>
    public static readonly AttachedProperty<NavigationRegion?> RegionProperty =
        AvaloniaProperty.RegisterAttached<AppShell, NavigationPage, NavigationRegion?>("Region");

    /// <summary>Clear the last page on Back after all leave checks allow it. By default Back goes to the parent.</summary>
    public static readonly AttachedProperty<bool> ClearRootOnBackProperty =
        AvaloniaProperty.RegisterAttached<AppShell, NavigationPage, bool>("ClearRootOnBack");

    public static NavigationRegion? GetRegion(NavigationPage host) => host.GetValue(RegionProperty);
    public static void SetRegion(NavigationPage host, NavigationRegion? value) => host.SetValue(RegionProperty, value);
    public static bool GetClearRootOnBack(NavigationPage host) => host.GetValue(ClearRootOnBackProperty);

    public static void SetClearRootOnBack(NavigationPage host, bool value) =>
        host.SetValue(ClearRootOnBackProperty, value);

    // Legacy XAML uses these fields. Both spellings share a single source and a single observer.
    [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
    public static readonly AttachedProperty<NavigationRegion?> RegionHistoryProperty = RegionHistory.SourceProperty;

    [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
    public static readonly AttachedProperty<double> PaneWidthProperty = RegionHistory.MinPaneWidthProperty;

    [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
    public static readonly AttachedProperty<int> MaxPanesProperty = RegionHistory.MaxVisiblePanesProperty;

    public static NavigationRegion? GetRegionHistory(ItemsControl host) => host.GetValue(RegionHistoryProperty);

    public static void SetRegionHistory(ItemsControl host, NavigationRegion? value) =>
        host.SetValue(RegionHistoryProperty, value);

    public static double GetPaneWidth(ItemsControl host) => host.GetValue(PaneWidthProperty);
    public static void SetPaneWidth(ItemsControl host, double value) => host.SetValue(PaneWidthProperty, value);
    public static int GetMaxPanes(ItemsControl host) => host.GetValue(MaxPanesProperty);
    public static void SetMaxPanes(ItemsControl host, int value) => host.SetValue(MaxPanesProperty, value);

    static AppShell()
    {
        RegionProperty.Changed.AddClassHandler<NavigationPage>(RegionBinding.Changed);
        ClearRootOnBackProperty.Changed.AddClassHandler<NavigationPage>(static (host, _) =>
            GetRegion(host)?.Session.Publish());
        CanLeaveCommandProperty.Changed.AddClassHandler<Page>(static (page, _) => PageLeaveGuard.Update(page));
    }

    public AppShell()
    {
        _currentPageChanged = OnCurrentPageChanged;
        Tabs = new SectionTabs(this);
        Sections = new SectionSelection(this);
        _selectionCommand = new SelectionCommand(this);
        _backCommand = new NavigationBackCommand(this);
        Bind(TabStripPlacementProperty, this.GetObservable(_fallbackTabStripPlacementProperty), BindingPriority.Style);
        ItemsView.CollectionChanged += OnItemsChanged;
        Selection.LostSelection += Sections.OnLostSelection;
    }

    public static ICommand? GetCanLeaveCommand(Page page) => page.GetValue(CanLeaveCommandProperty);

    public static void SetCanLeaveCommand(Page page, ICommand? command) =>
        page.SetValue(CanLeaveCommandProperty, command);

    /// <summary>Compatibility alias. Use TabStripPlacement to read or set the effective side.</summary>
    [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
    public TabPlacement TabPlacement
    {
        get => ToTabPlacement(TabStripPlacement);
        set => TabStripPlacement = value switch
        {
            TabPlacement.Bottom => Dock.Bottom,
            TabPlacement.Left => Dock.Left,
            TabPlacement.Right => Dock.Right,
            _ => Dock.Top
        };
    }

    /// <summary>Builds a section the first time its item is seen. Kept until that item leaves the source.</summary>
    public IDataTemplate? SectionTemplate
    {
        get => GetValue(SectionTemplateProperty);
        set => SetValue(SectionTemplateProperty, value);
    }

    public IDataTemplate? NavigationItemTemplate
    {
        get => GetValue(NavigationItemTemplateProperty);
        set => SetValue(NavigationItemTemplateProperty, value);
    }

    public bool HandleSystemBack
    {
        get => GetValue(HandleSystemBackProperty);
        set => SetValue(HandleSystemBackProperty, value);
    }

    /// <summary>Bind the section strip or rail in a custom control template to this property.</summary>
    public bool IsNavigationEffectivelyVisible => _isNavigationEffectivelyVisible;

    public ShellSection? SelectedSection => _selectedSection;

    /// <summary>The committed item. Assign a new item to request a guarded section change.</summary>
    public object? ActiveItem
    {
        get => Sections.CommittedItem;
        set => Sections.RequestActiveItem(value);
    }

    public IReadOnlyList<ShellNavigationItem> NavigationItems => _navigationItems;

    public ICommand SelectItemCommand => _selectionCommand;

    public ICommand BackCommand => _backCommand;

    internal CancellationToken NavigationAttachmentToken => AttachedSession?.AttachmentToken ?? default;

    public bool IsAdaptive
    {
        get => GetValue(IsAdaptiveProperty);
        set => SetValue(IsAdaptiveProperty, value);
    }

    public AppShellSession? Session
    {
        get => GetValue(SessionProperty);
        set => SetValue(SessionProperty, value);
    }

    public INavigator ShellNavigation => EffectiveSession.Navigation;

    private AppShellSession EffectiveSession =>
        Session ?? LazyInitializer.EnsureInitialized(ref _defaultSession, static () => new AppShellSession());

    public double WideLayoutMinWidth
    {
        get => GetValue(WideLayoutMinWidthProperty);
        set => SetValue(WideLayoutMinWidthProperty, value);
    }

    protected override AutomationPeer OnCreateAutomationPeer() => new AppShellAutomationPeer(this);

    protected override bool RegisterContentPresenter(ContentPresenter presenter)
    {
        // Keep TabControl's selection and transitions, but let each presenter manage
        // its own children. Inline sections already belong to ItemsControl's logical
        // children and must not be removed from that list on every switch.
        base.RegisterContentPresenter(presenter);
        return false;
    }

    protected override Control CreateContainerForItemOverride(object? item, int index, object? recycleKey) =>
        new AppShellTabItem();

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        UpdatePlacement();
        UpdateSelectedSection();
        AttachSession();
        if (AttachedSession is null)
        {
            return;
        }

        _selectionCommand.ObserveSections(_navigationItems);
        _backHost = TopLevel.GetTopLevel(this);
        if (_backHost is { } topLevel)
        {
            topLevel.BackRequested += OnSystemBack;
        }

        _selectionCommand.Invalidate();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        if (_backHost is { } topLevel)
        {
            topLevel.BackRequested -= OnSystemBack;
            _backHost = null;
        }

        _selectionCommand.ObserveSections([]);
        var previous = AttachedSession;
        _detachedSession = previous;
        AttachedSession = null;
        if (previous is not null)
        {
            previous.Navigation.Changed -= OnNavigationChanged;
        }

        previous?.Detach(this);
        _backCommand.Invalidate();
        base.OnDetachedFromVisualTree(e);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        if (change.Property == ItemsSourceProperty && !Sections.UpdatingItemsSource)
        {
            Sections.UpdatingItemsSource = true;
            try
            {
                base.OnPropertyChanged(change);
                Sections.RestoreRetainedSelection(usePendingItem: true);
            }
            finally
            {
                Sections.UpdatingItemsSource = false;
            }

            Sections.RefreshSectionItems();
            Sections.OnSelectedItemChanged();
            Sections.ApplyPendingActiveItem();
            return;
        }

        base.OnPropertyChanged(change);

        if (change.Property == SessionProperty && AttachedSession is not null)
        {
            AttachSession();
        }
        else if (change.Property == SelectedItemProperty)
        {
            Sections.OnSelectedItemChanged();
        }
        else if (change.Property == SectionTemplateProperty)
        {
            RefreshNavigationItems();
            Tabs.RefreshRealizedTabs();
            UpdateSelectedSection();
            Sections.ApplyPendingActiveItem();
        }
        else if (change.Property == NavigationItemTemplateProperty || change.Property == ItemTemplateProperty)
        {
            Tabs.RefreshRealizedTabs();
        }

        if (change.Property == BoundsProperty || change.Property == IsAdaptiveProperty ||
            change.Property == WideLayoutMinWidthProperty)
        {
            UpdatePlacement();
        }
        else if (change.Property == TabStripPlacementProperty)
        {
            RaisePropertyChanged(TabPlacementProperty, ToTabPlacement(change.GetOldValue<Dock>()), TabPlacement);
        }
    }

    public override bool UpdateSelectionFromEvent(Control container, RoutedEventArgs eventArgs)
    {
        var index = IndexFromContainer(container);
        if (!eventArgs.Handled && container.IsEffectivelyEnabled && index >= 0 && index < ItemsView.Count &&
            ItemsView[index] is { } item && AttachedSession is { } session)
        {
            var pointerSelection = eventArgs is PointerEventArgs pointer &&
                                   pointer.Properties.PointerUpdateKind is PointerUpdateKind.LeftButtonPressed
                                       or PointerUpdateKind.LeftButtonReleased &&
                                   ShouldTriggerSelection(container, pointer);
            if (index == SelectedIndex && pointerSelection && SelectedSection is { } section &&
                (section.HasReselectAction || SectionSelection.NeedsSectionRoot(section) ||
                 session.EventTracker?.ObservesReselection == true) &&
                TabbedPage.GetIsTabEnabled(section))
            {
                Sections.ClearPendingItem();
                if (section.HasReselectAction || SectionSelection.NeedsSectionRoot(section))
                {
                    Sections.RequestSelection(session, item, reselect: true);
                }
                else
                {
                    session.EventTracker?.Reselected(section);
                }

                eventArgs.Handled = true;
                return true;
            }

            var wantsSelection = pointerSelection ||
                                 eventArgs is FocusChangedEventArgs { NavigationMethod: NavigationMethod.Directional };
            if (index != SelectedIndex && wantsSelection)
            {
                Sections.ClearPendingItem();
                if (session.HasSectionGuard(SelectedSection))
                {
                    Sections.RequestSelection(session, item);
                    eventArgs.Handled = true;
                    return true;
                }
            }
        }

        return base.UpdateSelectionFromEvent(container, eventArgs);
    }

    internal void CommitSelection(object item) => Sections.CommitSelection(item);

    internal int IndexOfSectionItem(object? item) => Sections.IndexOfSectionItem(item);

    internal ShellSection? ResolveSection(object? item) => Sections.ResolveSection(item);

    internal void NotifyActiveItemChanged(object? previous, object? item) =>
        RaisePropertyChanged(ActiveItemProperty, previous, item);

    internal void ReportNavigationFailure(Exception exception) => NavigationFailed?.Invoke(this, exception);

    protected override void PrepareContainerForItemOverride(Control element, object? item, int index)
    {
        if (element is TabItem tab && Sections.ResolveSection(item) is { } section)
        {
            Tabs.ConfigureTab(tab, item, section);
        }

        base.PrepareContainerForItemOverride(element, item, index);
    }

    protected override void ClearContainerForItemOverride(Control element)
    {
        if (element is TabItem tab)
        {
            Tabs.ClearTabBindings(tab);
        }

        base.ClearContainerForItemOverride(element);
    }

    private void OnItemsChanged(object? sender, NotifyCollectionChangedEventArgs args)
    {
        // ItemsControl handles Add and Remove for inline controls, but not index assignment.
        if (ItemsSource is null && args.Action == NotifyCollectionChangedAction.Replace &&
            args.OldItems is [var previous] && args.NewItems is [var next] && !ReferenceEquals(previous, next))
        {
            if (previous is ShellSection oldSection)
            {
                LogicalChildren.Remove(oldSection);
            }

            if (next is ShellSection newSection && newSection.Parent is null)
            {
                LogicalChildren.Add(newSection);
            }
        }

        Sections.OnItemsChanged();
    }

    internal void RefreshNavigationItems()
    {
        var items = new List<ShellNavigationItem>(ItemsView.Count);
        foreach (var item in ItemsView)
        {
            if (item is not null && Sections.ResolveSection(item) is { } section)
            {
                items.Add(new ShellNavigationItem(item, section));
            }
        }

        if (AttachedSession is not null)
        {
            _selectionCommand.ObserveSections(items);
        }

        SetAndRaise(NavigationItemsProperty, ref _navigationItems, items.AsReadOnly());
        _selectionCommand.Invalidate();
    }

    internal void ObserveNavigationVisibility(Page? page)
    {
        if (ReferenceEquals(_visibilityPage, page))
        {
            return;
        }

        if (_visibilityPage is not null)
        {
            _visibilityPage.PropertyChanged -= _currentPageChanged;
        }

        _visibilityPage = page;
        if (page is not null)
        {
            page.PropertyChanged += _currentPageChanged;
        }

        UpdateNavigationVisibility();
    }

    private void OnCurrentPageChanged(object? sender, AvaloniaPropertyChangedEventArgs change)
    {
        if (change.Property == IsNavigationVisibleProperty)
        {
            UpdateNavigationVisibility();
        }
        else if (change.Property == LifecycleProperty)
        {
            AttachedSession?.RefreshLifecycle();
        }
    }

    private void UpdateNavigationVisibility()
    {
        var visible = _visibilityPage is null || GetIsNavigationVisible(_visibilityPage);
        SetAndRaise(IsNavigationEffectivelyVisibleProperty, ref _isNavigationEffectivelyVisible, visible);
        if (!visible && ItemsPanelRoot is NavigationOverflowPanel overflow)
        {
            overflow.TryDismiss();
        }
    }

    internal void UpdateSelectedSection() => UpdateSelectedSection(SelectedItem);

    internal void UpdateSelectedSection(object? item)
    {
        SetAndRaise(SelectedSectionProperty, ref _selectedSection, Sections.ResolveSection(item));
        AttachedSession?.UpdateSelection();
    }

    internal Dock FallbackTabStripPlacement => _fallbackTabStripPlacement;

    private void UpdatePlacement()
    {
        // Changing TabControl's layout during attachment can suppress the first section template.
        // Wait for the first measured width before applying an adaptive side.
        if (IsAdaptive && Bounds.Width <= 0)
        {
            return;
        }

        var placement = !IsAdaptive ? Dock.Top : Bounds.Width >= WideLayoutMinWidth ? Dock.Left : Dock.Bottom;
        // Keep the original value source so styles and bindings applied by the app retain precedence.
        SetAndRaise(_fallbackTabStripPlacementProperty, ref _fallbackTabStripPlacement, placement);
    }

    private void AttachSession()
    {
        var session = EffectiveSession.Context;
        session.Attach(this);
        var previous = AttachedSession;
        AttachedSession = session;
        (previous ?? _detachedSession)?.TransferLifecycleTo(session);
        _detachedSession = null;
        if (previous is not null && !ReferenceEquals(previous, session))
        {
            previous.Navigation.Changed -= OnNavigationChanged;
            previous.Detach(this);
        }

        if (ReferenceEquals(AttachedSession, session))
        {
            if (!ReferenceEquals(previous, session))
            {
                session.Navigation.Changed += OnNavigationChanged;
            }

            session.UpdateSelection();
            _backCommand.Invalidate();
        }
    }

    private void OnNavigationChanged(object? sender, NavigationSnapshot snapshot) => _backCommand.Invalidate();

    private void OnSystemBack(object? sender, RoutedEventArgs e)
    {
        if (e.Handled || !HandleSystemBack || !IsEffectivelyVisible || !IsEffectivelyEnabled)
        {
            return;
        }

        if ((ItemsPanelRoot as NavigationOverflowPanel)?.TryDismiss() == true ||
            AttachedSession?.Overlays.TryDismissTop() == true)
        {
            e.Handled = true;
            return;
        }

        if (_backCommand.IsExecuting || BackCommand.CanExecute(null))
        {
            e.Handled = true;
            BackCommand.Execute(null);
        }
    }

    private static TabPlacement ToTabPlacement(Dock side) => side switch
    {
        Dock.Bottom => TabPlacement.Bottom,
        Dock.Left => TabPlacement.Left,
        Dock.Right => TabPlacement.Right,
        _ => TabPlacement.Top
    };
}

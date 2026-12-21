namespace AppShell.Avalonia.Controls;

using global::AppShell.Avalonia.Notifications;
using System.Collections.Specialized;
using System.Collections.ObjectModel;
using System.Windows.Input;
using global::Avalonia;
using global::Avalonia.Automation.Peers;
using global::Avalonia.Collections;
using Layouts;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Metadata;
using global::Avalonia.Controls.Presenters;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Controls.Templates;
using global::Avalonia.Data;
using global::Avalonia.Input;
using MenuKind = global::AppShell.Avalonia.Controls.NavigationMenu;
using global::Avalonia.Interactivity;
using global::AppShell.Avalonia.Controls.Automation;
using global::AppShell.Avalonia.Controls.Commands;
using global::AppShell.Avalonia.Controls.Drawers;
using global::AppShell.Avalonia.Controls.Overflow;
using global::AppShell.Avalonia.Controls.Sections;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Regions;
using global::AppShell.Avalonia.Navigation.Guards;
using global::AppShell.Avalonia.Lifecycle;
using global::AppShell.Avalonia.Navigation.Session;
using global::AppShell.Avalonia.Overlays.Modals;

/// <summary>Hosts top-level pages and adapts tab placement to the width of the shell.</summary>
/// <remarks>
/// For C# files with imports before the namespace, use an alias to avoid the root namespace collision.
/// Share an explicit session with the overlay host for notifications, restoration and window isolation.
/// <code>
/// using Shell = global::AppShell.Avalonia.Controls.AppShell;
/// </code>
/// The built-in menu uses a Border surface containing a ScrollViewer. Docked menus use a Decorator,
/// expandable rails use a SplitView, and drawers use a DrawerPage with a Button toggle.
/// For a fully custom menu, omit the built-in menu parts and bind to <see cref="NavigationItems"/>
/// and <see cref="SelectItemCommand"/>. Pass the item's <see cref="ShellNavigationItem.Item"/> to the command.
/// </remarks>
[TemplatePart(NavigationMenuHost.DockPart, typeof(Decorator), IsRequired = false)]
[TemplatePart(NavigationMenuHost.SurfacePart, typeof(Border), IsRequired = false)]
[TemplatePart(NavigationMenuHost.ScrollPart, typeof(ScrollViewer), IsRequired = false)]
[TemplatePart(NavigationMenuHost.DrawerPart, typeof(DrawerPage), IsRequired = false)]
[TemplatePart(NavigationMenuHost.TogglePart, typeof(Button), IsRequired = false)]
[TemplatePart(NavigationMenuHost.RailPart, typeof(SplitView), IsRequired = false)]
[TemplatePart(NavigationRail.TogglePart, typeof(Button), IsRequired = false)]
[TemplatePart(NavigationRail.BackdropPart, typeof(Button), IsRequired = false)]
[TemplatePart(SectionContentPart, typeof(TransitioningContentControl), IsRequired = false)]
public sealed class AppShell : TabControl, INavigationMenu
{
    private const string SectionContentPart = "PART_SectionContent";

    /// <summary>A panel above the shell's content hosts the optional application drawers in a custom template.</summary>
    public const string DrawersPart = "PART_Drawers";

    private ShellDrawers? _drawers;
    private DrawerBackdrop? _drawerBackdrop;
    private Panel? _drawerHost;
    private Control? _drawerContent;

    /// <summary>The main content surface whose margins reserve space for split drawers.</summary>
    public const string DrawerContentPart = "PART_DrawerContent";

    /// <summary>Independent application drawers. Set <see cref="DrawerPage.Drawer"/> on each panel.</summary>
    /// <remarks>Use two-way bindings for <see cref="DrawerPage.IsOpen"/>. Back closes the most recently
    /// opened dismissible drawer after window overlays and the main menu. Cancelling DrawerPage.Closing
    /// preserves the drawer and its page. A drawer can belong to only one collection at a time.
    /// Use <see cref="Drawer.BackdropScopeProperty"/> to extend the top overlay's backdrop to this shell.</remarks>
    public ObservableCollection<DrawerPage> Drawers => _drawers ??= new ShellDrawers(this, _drawerHost, _drawerContent);

    internal void UpdateDrawerBackdrop(DrawerPage? top)
    {
        if (top is
            {
                BackdropBrush: not null,
                DisplayMode: SplitViewDisplayMode.Overlay or SplitViewDisplayMode.CompactOverlay
            } &&
            Drawer.GetBackdropScope(top) == DrawerBackdropScope.Shell)
        {
            (_drawerBackdrop ??= new DrawerBackdrop(this, VisualChildren)).Update(top);
        }
        else
        {
            _drawerBackdrop?.Update(null);
        }
    }

    internal bool CanDismissDrawer => _menu?.GroupOpen == true || IsNavigationDrawerOpen || _drawers?.Top is not null;

    internal NavigationResult? DismissTopDrawer()
    {
        if (_menu?.BackInGroup() == true)
        {
            return NavigationResult.Completed;
        }

        if (_openMenus is not { Count: > 0 })
        {
            return _drawers?.Dismiss();
        }

        var top = _openMenus[^1];
        top.Dismiss();
        return top.IsOpen ? NavigationResult.Rejected : NavigationResult.Completed;
    }

    public static readonly StyledProperty<object?> HeaderProperty =
        AvaloniaProperty.Register<AppShell, object?>(nameof(Header));

    public static readonly StyledProperty<IDataTemplate?> HeaderTemplateProperty =
        AvaloniaProperty.Register<AppShell, IDataTemplate?>(nameof(HeaderTemplate));

    /// <summary>Persistent window content above the navigation and application drawers.</summary>
    public object? Header
    {
        get => GetValue(HeaderProperty);
        set => SetValue(HeaderProperty, value);
    }

    /// <summary>Optional presentation for <see cref="Header"/>.</summary>
    public IDataTemplate? HeaderTemplate
    {
        get => GetValue(HeaderTemplateProperty);
        set => SetValue(HeaderTemplateProperty, value);
    }

    public static readonly StyledProperty<object?> FooterProperty =
        AvaloniaProperty.Register<AppShell, object?>(nameof(Footer));

    public static readonly StyledProperty<IDataTemplate?> FooterTemplateProperty =
        AvaloniaProperty.Register<AppShell, IDataTemplate?>(nameof(FooterTemplate));

    /// <summary>Persistent window content below the navigation and application drawers.</summary>
    public object? Footer
    {
        get => GetValue(FooterProperty);
        set => SetValue(FooterProperty, value);
    }

    /// <summary>Optional presentation for <see cref="Footer"/>.</summary>
    public IDataTemplate? FooterTemplate
    {
        get => GetValue(FooterTemplateProperty);
        set => SetValue(FooterTemplateProperty, value);
    }

    public static readonly StyledProperty<IDataTemplate?> SectionTemplateProperty =
        AvaloniaProperty.Register<AppShell, IDataTemplate?>(nameof(SectionTemplate));

    public static readonly StyledProperty<IDataTemplate?> NavigationGroupTemplateProperty =
        AvaloniaProperty.Register<AppShell, IDataTemplate?>(nameof(NavigationGroupTemplate));

    /// <summary>Header template receiving a SectionGroup. A layout may supply its own GroupTemplate.</summary>
    public IDataTemplate? NavigationGroupTemplate
    {
        get => GetValue(NavigationGroupTemplateProperty);
        set => SetValue(NavigationGroupTemplateProperty, value);
    }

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

    /// <summary>Whether this page shows the shell header. Independent of the native page bar.</summary>
    public static readonly AttachedProperty<bool> IsHeaderVisibleProperty =
        AvaloniaProperty.RegisterAttached<AppShell, Page, bool>("IsHeaderVisible", true);

    public static bool GetIsHeaderVisible(Page page) => page.GetValue(IsHeaderVisibleProperty);

    public static void SetIsHeaderVisible(Page page, bool value) => page.SetValue(IsHeaderVisibleProperty, value);

    public static readonly DirectProperty<AppShell, bool> IsHeaderEffectivelyVisibleProperty =
        AvaloniaProperty.RegisterDirect<AppShell, bool>(nameof(IsHeaderEffectivelyVisible),
            shell => shell.IsHeaderEffectivelyVisible, unsetValue: true);

    /// <summary>Bind the header presenter in a custom template to this value.</summary>
    public bool IsHeaderEffectivelyVisible => _isHeaderEffectivelyVisible;

    /// <summary>Whether this page shows the shell footer. Independent of the native page bar.</summary>
    public static readonly AttachedProperty<bool> IsFooterVisibleProperty =
        AvaloniaProperty.RegisterAttached<AppShell, Page, bool>("IsFooterVisible", true);

    public static bool GetIsFooterVisible(Page page) => page.GetValue(IsFooterVisibleProperty);

    public static void SetIsFooterVisible(Page page, bool value) => page.SetValue(IsFooterVisibleProperty, value);

    public static readonly DirectProperty<AppShell, bool> IsFooterEffectivelyVisibleProperty =
        AvaloniaProperty.RegisterDirect<AppShell, bool>(nameof(IsFooterEffectivelyVisible),
            shell => shell.IsFooterEffectivelyVisible, unsetValue: true);

    /// <summary>Bind the footer presenter in a custom template to this value.</summary>
    public bool IsFooterEffectivelyVisible => _isFooterEffectivelyVisible;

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

    public static readonly DirectProperty<AppShell, ICommand> ForwardCommandProperty =
        AvaloniaProperty.RegisterDirect<AppShell, ICommand>(nameof(ForwardCommand), shell => shell.ForwardCommand);

    public static readonly DirectProperty<AppShell, IReadOnlyList<ShellNavigationItem>> NavigationItemsProperty =
        AvaloniaProperty.RegisterDirect<AppShell, IReadOnlyList<ShellNavigationItem>>(
            nameof(NavigationItems), shell => shell.NavigationItems);

    public static readonly DirectProperty<AppShell, IReadOnlyList<NavigationNode>> NavigationTreeProperty =
        AvaloniaProperty.RegisterDirect<AppShell, IReadOnlyList<NavigationNode>>(
            nameof(NavigationTree), shell => shell.NavigationTree);

    public static readonly StyledProperty<AppShellSession?> SessionProperty =
        AvaloniaProperty.Register<AppShell, AppShellSession?>(nameof(Session),
            coerce: static (shell, session) => ((AppShell)shell).ValidateSession(session));

    public static readonly StyledProperty<NavigationMenu?> NavigationMenuProperty =
        AvaloniaProperty.Register<AppShell, NavigationMenu?>(nameof(NavigationMenu),
            coerce: static (owner, value) => ((AppShell)owner).CurrentLayout?.Menu ?? value);

    public static readonly StyledProperty<bool> IsRailExpandedProperty =
        AvaloniaProperty.Register<AppShell, bool>(nameof(IsRailExpanded), defaultBindingMode: BindingMode.TwoWay);

    /// <summary>Show a side rail as a full section list. Other menu kinds ignore this preference.</summary>
    /// <remarks>Bind to a custom toggle or enable <see cref="NavigationLayout.ShowExpandButton"/>.
    /// Inline expansion stays open on selection. A transient overlay can also be dismissed with Back.</remarks>
    public bool IsRailExpanded
    {
        get => GetValue(IsRailExpandedProperty);
        set => SetValue(IsRailExpandedProperty, value);
    }

    public static readonly StyledProperty<NavigationLabels> NavigationLabelsProperty =
        AvaloniaProperty.Register<AppShell, NavigationLabels>(nameof(NavigationLabels),
            coerce: static (owner, value) => ((AppShell)owner).CurrentLayout?.Labels ?? value);

    public static readonly StyledProperty<bool> IsNavigationFloatingProperty =
        AvaloniaProperty.Register<AppShell, bool>(nameof(IsNavigationFloating),
            coerce: static (owner, value) => ((AppShell)owner).CurrentLayout?.IsFloating ?? value);

    private LayoutRules<NavigationLayout>? _layouts;
    private NavigationMenuHost? _menu;
    private TransitioningContentControl? _sectionContent;
    private bool _changingLayout;
    internal NavigationLayout? CurrentLayout => _layouts?.Current;

    internal bool IsSideRail => NavigationMenu == MenuKind.Rail && TabStripPlacement is Dock.Left or Dock.Right;
    internal NavigationMenu? PresentedMenu => IsRailExpanded && IsSideRail ? MenuKind.Sidebar : NavigationMenu;

    TabControl INavigationMenu.Control => this;
    NavigationMenu? INavigationMenu.NavigationMenu => PresentedMenu;

    NavigationLabels INavigationMenu.NavigationLabels => IsRailExpanded && IsSideRail
        ? NavigationLabels.Always
        : NavigationLabels;

    NavigationLayout? INavigationMenu.CurrentLayout => CurrentLayout;
    int INavigationMenu.CommittedIndex => IndexOfSectionItem(ActiveItem);


    /// <summary>Optional width rules. The last matching rule with the highest minimum width wins.</summary>
    public AvaloniaList<NavigationLayout> NavigationLayouts =>
        (_layouts ??=
            new LayoutRules<NavigationLayout>(static rule => rule.MinWidth, () => UpdatePlacement(rulesChanged: true)))
        .Rules;

    /// <summary>The selected built-in menu. Null keeps the original tab theme.</summary>
    public NavigationMenu? NavigationMenu
    {
        get => GetValue(NavigationMenuProperty);
        set => SetValue(NavigationMenuProperty, value);
    }

    /// <summary>When to show labels. Sections without an icon keep their title.</summary>
    public NavigationLabels NavigationLabels
    {
        get => GetValue(NavigationLabelsProperty);
        set => SetValue(NavigationLabelsProperty, value);
    }

    /// <summary>Show a detached, rounded navigation surface.</summary>
    public bool IsNavigationFloating
    {
        get => GetValue(IsNavigationFloatingProperty);
        set => SetValue(IsNavigationFloatingProperty, value);
    }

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
    private NavigationForwardCommand? _forwardCommand;
    private Dock _fallbackTabStripPlacement = Dock.Top;
    private ShellSection? _selectedSection;
    private Page? _visibilityPage;
    private bool _isNavigationEffectivelyVisible = true;
    private bool _isHeaderEffectivelyVisible = true;
    private bool _isFooterEffectivelyVisible = true;
    private IReadOnlyList<ShellNavigationItem> _navigationItems = [];
    internal NavigationContext? AttachedSession { get; private set; }
    private NavigationContext? _detachedSession;

    internal SectionTabs Tabs { get; }
    internal bool UsesGroupedMenu => _menu?.UsesGroups == true;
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
    /// <remarks>
    /// The inherited SelectedItem, SelectedIndex and SelectionChanged represent the native selector.
    /// They can reflect a provisional selection while a guard is pending. Observe this property or
    /// <see cref="global::AppShell.Avalonia.Navigation.Events.SectionChanged"/> for committed section changes.
    /// </remarks>
    public object? ActiveItem
    {
        get => Sections.CommittedItem;
        set => Sections.RequestActiveItem(value);
    }

    public IReadOnlyList<ShellNavigationItem> NavigationItems => _navigationItems;

    private SectionHierarchy? _hierarchy;

    /// <summary>Window-local menu tree. A structural change publishes a new snapshot.
    /// Each node independently notifies selection, expansion and availability changes.</summary>
    public IReadOnlyList<NavigationNode> NavigationTree
    {
        get
        {
            if (_hierarchy is null)
            {
                _hierarchy = new SectionHierarchy(this);
                _hierarchy.Rebuild(AttachedSession is not null);
            }

            return _hierarchy.Roots;
        }
    }

    internal bool HasGroups => _hierarchy?.HasGroups == true;

    public ICommand SelectItemCommand => _selectionCommand;

    public ICommand BackCommand => _backCommand;

    /// <summary>Reopens the next page in the active section of this window.</summary>
    public ICommand ForwardCommand =>
        _forwardCommand ??= new NavigationForwardCommand(() => AttachedSession?.Navigation);

    internal bool HasForwardCommand => Volatile.Read(ref _forwardCommand) is not null;
    internal void RefreshForwardCommand() => _forwardCommand?.Invalidate();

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

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        _menu?.Dispose();
        ClearSectionContent();
        base.OnApplyTemplate(e);
        _menu = NavigationMenuHost.Connect(this, e.NameScope);
        _sectionContent = e.NameScope.Find(SectionContentPart) as TransitioningContentControl;
        _drawerHost = e.NameScope.Find<Panel>(DrawersPart);
        _drawerContent = e.NameScope.Find<Control>(DrawerContentPart);
        _drawers?.SetHost(_drawerHost, _drawerContent);
    }

    private void ClearSectionContent()
    {
        if (_sectionContent is not { } content)
        {
            return;
        }

        // The next control template can attach this same section immediately.
        _sectionContent = null;
        content.PageTransition = null;
        content.Content = null;
    }

    private List<NavigationMenuHost>? _openMenus;
    internal bool IsNavigationDrawerOpen => _openMenus is { Count: > 0 };

    internal void MenuOpened(NavigationMenuHost menu)
    {
        (_openMenus ??= []).Add(menu);
        AttachedSession?.Publish();
    }

    internal void MenuClosed(NavigationMenuHost menu)
    {
        _openMenus?.Remove(menu);
        AttachedSession?.Publish();
    }

    internal void DismissSectionMenus()
    {
        _menu?.SelectionChanged();
        if (_openMenus is { Count: > 0 })
        {
            _openMenus[^1].Dismiss();
        }
    }

    protected override bool RegisterContentPresenter(ContentPresenter presenter)
    {
        // Keep TabControl's selection and transitions, but let each presenter manage
        // its own children. Inline sections already belong to ItemsControl's logical
        // children and must not be removed from that list on every switch.
        base.RegisterContentPresenter(presenter);
        return false;
    }

    protected override Control CreateContainerForItemOverride(object? item, int index, object? recycleKey) =>
        Tabs.CreateTab(index);

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        UpdatePlacement();
        Sections.PrepareInitialSelection();
        AttachSession();
        if (AttachedSession is null)
        {
            return;
        }

        _selectionCommand.ObserveSections(_navigationItems);
        if (_hierarchy is not null || _navigationItems.Any(static item => item.Section.Group is not null))
        {
            RefreshGroups();
        }

        var window = TopLevel.GetTopLevel(this);
        _backCommand.Observe(window);
        _drawers?.ObserveWindow(window);

        _selectionCommand.Invalidate();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        _menu?.Deactivate();
        _backCommand.Observe(null);
        _drawers?.ObserveWindow(null);

        _hierarchy?.Disconnect();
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
        RefreshForwardCommand();
        base.OnDetachedFromVisualTree(e);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        if (change.Property == TemplateProperty)
        {
            _menu?.Dispose();
            _menu = null;
            ClearSectionContent();
            _drawers?.SetHost(null, null);
            _drawerContent = null;
            _drawerHost = null;
        }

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

        if (change.Property == SelectedIndexProperty && _sectionContent is { } content)
        {
            content.IsTransitionReversed = change.GetNewValue<int>() < change.GetOldValue<int>();
        }

        if (change.Property == TabStripPlacementProperty && _menu is not null &&
            ItemsPanelRoot is NavigationOverflowPanel panel)
        {
            Tabs.BeginPlacementChange(panel);
            try
            {
                base.OnPropertyChanged(change);
            }
            finally
            {
                Tabs.EndPlacementChange();
            }
        }
        else
        {
            base.OnPropertyChanged(change);
        }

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
            _menu?.RefreshGroups();
        }
        else if (change.Property == NavigationGroupTemplateProperty)
        {
            _menu?.RefreshGroups();
        }

        var railChanged = (change.Property == IsRailExpandedProperty || change.Property == HandleSystemBackProperty) &&
                          IsSideRail && IsNavigationEffectivelyVisible;
        if (!_changingLayout && (railChanged || change.Property == NavigationMenuProperty ||
                                 change.Property == NavigationLabelsProperty ||
                                 change.Property == IsNavigationFloatingProperty ||
                                 change.Property == TabStripPlacementProperty))
        {
            ApplyMenu();
        }
        else if (change.Property == SelectedSectionProperty)
        {
            _hierarchy?.Select(SelectedSection);
            DismissSectionMenus();
        }
        else if (change.Property == IsNavigationEffectivelyVisibleProperty)
        {
            _menu?.Apply();
        }

        if (change.Property == BoundsProperty || change.Property == IsAdaptiveProperty ||
            change.Property == WideLayoutMinWidthProperty)
        {
            UpdatePlacement();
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
                 session.EventTracker?.ObservesReselection == true || IsNavigationDrawerOpen) &&
                section.IsAvailable)
            {
                Sections.ClearPendingItem();
                if (section.HasReselectAction || SectionSelection.NeedsSectionRoot(section))
                {
                    _ = Sections.RequestSelectionAsync(session, item, reselect: true, anchor: container);
                }
                else
                {
                    session.EventTracker?.Reselected(section);
                    DismissSectionMenus();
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
                    _ = Sections.RequestSelectionAsync(session, item);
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

    internal void ReportNavigationFailure(Exception exception) =>
        ObserverDelivery.Notify(NavigationFailed, this, exception);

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
        var hasGroups = false;
        foreach (var item in ItemsView)
        {
            if (item is not null && Sections.ResolveSection(item) is { } section)
            {
                items.Add(new ShellNavigationItem(item, section));
                hasGroups |= section.Group is not null;
            }
        }

        if (AttachedSession is not null)
        {
            _selectionCommand.ObserveSections(items);
        }

        SetAndRaise(NavigationItemsProperty, ref _navigationItems, items.AsReadOnly());
        if (_hierarchy is not null || AttachedSession is not null && hasGroups)
        {
            RefreshGroups();
        }
        else
        {
            _selectionCommand.Invalidate();
        }
    }

    internal void RefreshGroups()
    {
        _hierarchy ??= new SectionHierarchy(this);
        var old = _hierarchy.Roots;
        _hierarchy.Rebuild(AttachedSession is not null);
        RaisePropertyChanged(NavigationTreeProperty, old, _hierarchy.Roots);
        PseudoClasses.Set(":navigation-menu", HasGroups || NavigationMenu is not null || _layouts?.Rules.Count > 0);
        _menu?.RefreshGroups();
        Tabs.RefreshRealizedTabs();
        _selectionCommand.Invalidate();
        AttachedSession?.OnSectionAvailabilityChanged();
    }

    internal void RefreshGroupAvailability()
    {
        if (_hierarchy is not null)
        {
            _hierarchy.UpdateAvailability();
            if (HasGroups && !UsesGroupedMenu)
            {
                for (var i = 0; i < ItemsView.Count; i++)
                {
                    if (ResolveSection(ItemsView[i]) is { Group: not null } section &&
                        ContainerFromIndex(i) is TabItem tab)
                    {
                        tab.SetCurrentValue(IsEnabledProperty, section.IsAvailable);
                    }
                }
            }
        }

        _selectionCommand.Invalidate();
        AttachedSession?.OnSectionAvailabilityChanged();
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
        if (change.Property == IsNavigationVisibleProperty || change.Property == IsHeaderVisibleProperty ||
            change.Property == IsFooterVisibleProperty)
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
        SetAndRaise(IsHeaderEffectivelyVisibleProperty, ref _isHeaderEffectivelyVisible,
            _visibilityPage is null || GetIsHeaderVisible(_visibilityPage));
        SetAndRaise(IsFooterEffectivelyVisibleProperty, ref _isFooterEffectivelyVisible,
            _visibilityPage is null || GetIsFooterVisible(_visibilityPage));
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

    internal void UpdatePlacement(bool rulesChanged = false)
    {
        // Changing TabControl's layout during attachment can suppress the first section template.
        // Wait for the first measured width before applying an adaptive side.
        if (IsAdaptive && Bounds.Width <= 0)
        {
            if (_layouts is not null)
            {
                PseudoClasses.Set(":navigation-menu",
                    HasGroups || _layouts.Rules.Count > 0 || NavigationMenu is not null);
            }

            return;
        }

        var previous = CurrentLayout;
        var changed = _layouts?.Select(IsAdaptive ? Bounds.Width : -1) == true;
        var placement = CurrentLayout?.Placement ??
                        (!IsAdaptive ? Dock.Top : Bounds.Width >= WideLayoutMinWidth ? Dock.Left : Dock.Bottom);
        if (!changed && !rulesChanged && _fallbackTabStripPlacement == placement)
        {
            if (NavigationMenu == MenuKind.Drawer)
            {
                _menu?.UpdateDrawerLength();
            }

            return;
        }

        _changingLayout = true;
        try
        {
            if (changed)
            {
                CoerceValue(NavigationMenuProperty);
                CoerceValue(NavigationLabelsProperty);
                CoerceValue(IsNavigationFloatingProperty);
            }

            // Preserve explicit placements and bindings at their original priority.
            SetAndRaise(_fallbackTabStripPlacementProperty, ref _fallbackTabStripPlacement, placement);
        }
        finally
        {
            _changingLayout = false;
        }

        if (!ReferenceEquals(previous?.ItemTemplate, CurrentLayout?.ItemTemplate))
        {
            Tabs.RefreshRealizedTabs();
        }

        ApplyMenu();
    }

    private void ApplyMenu()
    {
        PseudoClasses.Set(":navigation-menu", HasGroups || NavigationMenu is not null || _layouts?.Rules.Count > 0);
        if (_menu is not null)
        {
            _menu.Apply();
            Tabs.UpdateLayout();
        }
    }

    private const string BusySession =
        "Finish native navigation and close native modal pages before switching sessions.";

    private AppShellSession? ValidateSession(AppShellSession? next)
    {
        if ((AttachedSession ?? _detachedSession) is { } current && next?.Context != current &&
            (_navigationItems.Any(item => (item.Section.IsNavigating || item.Section.ModalStack.Count != 0) &&
                                          (current.Pages.HasSessionPages(item.Section) ||
                                           item.Section.RootPageRequest is not null)) ||
             current.Regions?.HasNativeTransition == true))
        {
            throw new InvalidOperationException(BusySession);
        }

        return next;
    }

    private void AttachSession()
    {
        var session = EffectiveSession.Context;
        session.Attach(this);
        var previous = AttachedSession;
        AttachedSession = session;
        var original = previous ?? _detachedSession;
        if (original is not null && original != session)
        {
            original.TransferTo(session);
        }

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
            RefreshForwardCommand();
        }
    }

    private void OnNavigationChanged(object? sender, NavigationSnapshot snapshot) => _backCommand.Invalidate();
}

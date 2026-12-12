namespace AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Navigation;
using global::AppShell.Avalonia.Overlays;

using System.Collections.Specialized;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using global::Avalonia;
using global::Avalonia.Automation;
using global::Avalonia.Automation.Peers;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Templates;
using global::Avalonia.Data;
using global::Avalonia.Input;
using global::Avalonia.Interactivity;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;

/// <summary>Hosts top-level pages and adapts tab placement to the width of the shell.</summary>
public sealed class AppShell : TabControl
{
    private const string InvalidSectionTemplate = "SectionTemplate must build a ShellSection.";

    public static readonly StyledProperty<TabPlacement> TabPlacementProperty =
        AvaloniaProperty.Register<AppShell, TabPlacement>(nameof(TabPlacement), TabPlacement.Top,
            coerce: static (control, placement) => ((AppShell)control).ResolvePlacement(placement));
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

    public static ICommand? GetBackHandler(Page page) => page.GetValue(BackHandlerProperty);
    public static void SetBackHandler(Page page, ICommand? value) => page.SetValue(BackHandlerProperty, value);

    public static readonly DirectProperty<AppShell, ShellSection?> SelectedSectionProperty =
        AvaloniaProperty.RegisterDirect<AppShell, ShellSection?>(nameof(SelectedSection), shell => shell.SelectedSection);
    public static readonly DirectProperty<AppShell, object?> ActiveItemProperty =
        AvaloniaProperty.RegisterDirect<AppShell, object?>(nameof(ActiveItem), shell => shell.ActiveItem,
            (shell, item) => shell.ActiveItem = item, defaultBindingMode: BindingMode.TwoWay);
    public static readonly DirectProperty<AppShell, ICommand> SelectItemCommandProperty =
        AvaloniaProperty.RegisterDirect<AppShell, ICommand>(nameof(SelectItemCommand), shell => shell.SelectItemCommand);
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

    private static readonly DirectProperty<AppShell, Dock> FallbackTabStripPlacementProperty =
        AvaloniaProperty.RegisterDirect<AppShell, Dock>(nameof(FallbackTabStripPlacement),
            static shell => shell.FallbackTabStripPlacement);

    private readonly Dictionary<object, ShellSection> _sections = new(new SectionItemComparer());
    private readonly Dictionary<TabItem, IDisposable[]> _tabBindings = new();
    private readonly AppShellSession _defaultSession = new();
    private readonly SelectionCommand _selectionCommand;
    private readonly NavigationBackCommand _backCommand;
    private Dock _fallbackTabStripPlacement = Dock.Top;
    private ShellSection? _selectedSection;
    private IReadOnlyList<ShellNavigationItem> _navigationItems = [];
    private AppShellSession? _attachedSession;
    private TopLevel? _backHost;
    private object? _committedItem;
    private object? _pendingActiveItem;
    private bool _acceptingSelection;
    private bool _restoringSelection;
    private bool _updatingItemsSource;

    public ModalOptions Dialogs
    {
        get => field ??= new ModalOptions { DismissOn = ModalOptions.DialogDefaults };
        set
        {
            field = value ?? throw new ArgumentNullException(nameof(value));
            _attachedSession?.Overlays.RefreshDismissal();
        }
    }

    public ModalOptions BottomSheets
    {
        get => field ??= new ModalOptions();
        set
        {
            field = value ?? throw new ArgumentNullException(nameof(value));
            _attachedSession?.Overlays.RefreshDismissal();
        }
    }

    public ModalOptions Popups
    {
        get => field ??= new ModalOptions();
        set
        {
            field = value ?? throw new ArgumentNullException(nameof(value));
            _attachedSession?.Overlays.RefreshDismissal();
        }
    }

    public event EventHandler<Exception>? NavigationFailed;

    static AppShell()
    {
        CanLeaveCommandProperty.Changed.AddClassHandler<Page>(static (page, _) => PageLeaveGuard.Update(page));
    }

    public AppShell()
    {
        _selectionCommand = new SelectionCommand(this);
        _backCommand = new NavigationBackCommand(this);
        Bind(TabStripPlacementProperty, this.GetObservable(FallbackTabStripPlacementProperty), BindingPriority.Style);
        ItemsView.CollectionChanged += OnItemsChanged;
        Selection.LostSelection += OnLostSelection;
    }

    public static ICommand? GetCanLeaveCommand(Page page) => page.GetValue(CanLeaveCommandProperty);

    public static void SetCanLeaveCommand(Page page, ICommand? command) => page.SetValue(CanLeaveCommandProperty, command);

    public TabPlacement TabPlacement
    {
        get => GetValue(TabPlacementProperty);
        set => SetValue(TabPlacementProperty, value);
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

    public ShellSection? SelectedSection => _selectedSection;
    /// <summary>The committed item. Assign a new item to request a guarded section change.</summary>
    public object? ActiveItem
    {
        get => _committedItem;
        set
        {
            _pendingActiveItem = null;
            if (value is null || _sections.Comparer.Equals(_committedItem, value))
            {
                return;
            }

            _pendingActiveItem = value;
            ApplyPendingActiveItem();
        }
    }

    public IReadOnlyList<ShellNavigationItem> NavigationItems => _navigationItems;
    public ICommand SelectItemCommand => _selectionCommand;
    public ICommand BackCommand => _backCommand;

    internal CancellationToken NavigationAttachmentToken => _attachedSession?.AttachmentToken ?? default;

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

    public IAppShellNavigation ShellNavigation => (Session ?? _defaultSession).Navigation;

    public double WideLayoutMinWidth
    {
        get => GetValue(WideLayoutMinWidthProperty);
        set => SetValue(WideLayoutMinWidthProperty, value);
    }

    protected override AutomationPeer OnCreateAutomationPeer() => new AppShellAutomationPeer(this);

    protected override Control CreateContainerForItemOverride(object? item, int index, object? recycleKey) =>
        new AppShellTabItem();

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        UpdatePlacement();
        UpdateSelectedSection();
        AttachSession();
        if (_attachedSession is null)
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
        var previous = _attachedSession;
        _attachedSession = null;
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
        if (change.Property == ItemsSourceProperty && !_updatingItemsSource)
        {
            _updatingItemsSource = true;
            try
            {
                base.OnPropertyChanged(change);
                RestoreRetainedSelection(usePendingItem: true);
            }
            finally
            {
                _updatingItemsSource = false;
            }

            RefreshSectionItems();
            OnSelectedItemChanged();
            ApplyPendingActiveItem();
            return;
        }

        base.OnPropertyChanged(change);

        if (change.Property == SessionProperty && _attachedSession is not null)
        {
            AttachSession();
        }
        else if (change.Property == SelectedItemProperty)
        {
            OnSelectedItemChanged();
        }
        else if (change.Property == SectionTemplateProperty)
        {
            RefreshNavigationItems();
            RefreshRealizedTabs();
            UpdateSelectedSection();
            ApplyPendingActiveItem();
        }
        else if (change.Property == NavigationItemTemplateProperty || change.Property == ItemTemplateProperty)
        {
            RefreshRealizedTabs();
        }

        if (change.Property == BoundsProperty || change.Property == IsAdaptiveProperty ||
            change.Property == WideLayoutMinWidthProperty)
        {
            CoerceValue(TabPlacementProperty);
            UpdatePlacement();
        }
        else if (change.Property == TabPlacementProperty)
        {
            UpdatePlacement();
        }
    }

    public override bool UpdateSelectionFromEvent(Control container, RoutedEventArgs eventArgs)
    {
        var index = IndexFromContainer(container);
        if (!eventArgs.Handled && container.IsEffectivelyEnabled && index >= 0 && index < ItemsView.Count &&
            ItemsView[index] is { } item && _attachedSession is { } session)
        {
            var pointerSelection = eventArgs is PointerEventArgs pointer &&
                pointer.Properties.PointerUpdateKind is PointerUpdateKind.LeftButtonPressed or PointerUpdateKind.LeftButtonReleased &&
                ShouldTriggerSelection(container, pointer);
            if (index == SelectedIndex && pointerSelection && SelectedSection is { } section &&
                (section.HasReselectAction || NeedsSectionRoot(section)) && TabbedPage.GetIsTabEnabled(section))
            {
                _pendingActiveItem = null;
                RequestSelection(session, item, reselect: true);
                eventArgs.Handled = true;
                return true;
            }

            var wantsSelection = pointerSelection ||
                eventArgs is FocusChangedEventArgs { NavigationMethod: NavigationMethod.Directional };
            if (index != SelectedIndex && wantsSelection)
            {
                _pendingActiveItem = null;
                if (session.HasSectionGuard(_selectedSection))
                {
                    RequestSelection(session, item);
                    eventArgs.Handled = true;
                    return true;
                }
            }
        }

        return base.UpdateSelectionFromEvent(container, eventArgs);
    }

    private void OnSelectedItemChanged()
    {
        if (_restoringSelection || _updatingItemsSource)
        {
            return;
        }

        var requested = SelectedItem;
        if (!_acceptingSelection && requested is not null && _committedItem is { } previous &&
            IndexOfSectionItem(previous) >= 0 && _attachedSession is { } session &&
            session.HasSectionGuard(_selectedSection) && !_sections.Comparer.Equals(requested, previous))
        {
            Dispatcher.UIThread.Post(() => RestoreAndRequestSelection(session, previous, requested),
                DispatcherPriority.Send);
            return;
        }

        PublishActiveItem(requested);
        UpdateSelectedSection();
    }

    private void RestoreAndRequestSelection(AppShellSession session, object previous, object requested)
    {
        if (!ReferenceEquals(_attachedSession, session) || !_sections.Comparer.Equals(SelectedItem, requested))
        {
            return;
        }

        var previousIndex = IndexOfSectionItem(previous);
        if (previousIndex < 0)
        {
            PublishActiveItem(SelectedItem);
            UpdateSelectedSection();
            return;
        }

        _restoringSelection = true;
        try
        {
            SetCurrentValue(SelectedIndexProperty, previousIndex);
        }
        finally
        {
            _restoringSelection = false;
        }

        RequestSelection(session, requested);
    }

    internal void CommitSelection(object item)
    {
        var index = IndexOfSectionItem(item);
        if (index < 0)
        {
            return;
        }

        _pendingActiveItem = null;
        _acceptingSelection = true;
        try
        {
            SetCurrentValue(SelectedIndexProperty, index);
        }
        finally
        {
            _acceptingSelection = false;
        }

        PublishActiveItem(SelectedItem);
        UpdateSelectedSection();
    }

    private void PublishActiveItem(object? item)
    {
        var previous = _committedItem;
        if (!_sections.Comparer.Equals(previous, item))
        {
            _committedItem = item;
            RaisePropertyChanged(ActiveItemProperty, previous, item);
        }
    }

    internal void ReportNavigationFailure(Exception exception) => NavigationFailed?.Invoke(this, exception);

    private async void RequestSelection(AppShellSession session, object item, bool reselect = false)
    {
        try
        {
            await session.SelectItemAsync(item, reselect);
        }
        catch (Exception exception)
        {
            NavigationFailed?.Invoke(this, exception);
        }
    }

    private void SelectRequestedItem(object item, bool reselect = false)
    {
        if (ResolveSection(item) is not { } target || !TabbedPage.GetIsTabEnabled(target))
        {
            return;
        }

        if (_attachedSession is { } session &&
            (session.HasSectionGuard(SelectedSection) || reselect && ReferenceEquals(target, SelectedSection) &&
                (target.HasReselectAction || NeedsSectionRoot(target))))
        {
            RequestSelection(session, item, reselect);
        }
        else
        {
            CommitSelection(item);
        }
    }

    private static bool NeedsSectionRoot(ShellSection section) =>
        section.RootPageRequest is not null && section.Content is null && section.NavigationStack.Count == 0;

    protected override void PrepareContainerForItemOverride(Control element, object? item, int index)
    {
        if (element is TabItem tab && ResolveSection(item) is { } section)
        {
            ConfigureTab(tab, item, section);
        }

        base.PrepareContainerForItemOverride(element, item, index);
    }

    private void RefreshRealizedTabs()
    {
        for (var index = 0; index < ItemsView.Count; index++)
        {
            var item = ItemsView[index];
            if (ContainerFromIndex(index) is TabItem tab && ResolveSection(item) is { } section)
            {
                ConfigureTab(tab, item, section);
            }
        }
    }

    private void ConfigureTab(TabItem tab, object? item, ShellSection section)
    {
        ClearTabBindings(tab);
        tab.SetCurrentValue(TabItem.ContentProperty, section);
        var bindings = new List<IDisposable>(5)
        {
            tab.Bind(TabItem.IconProperty, section.GetObservable(ShellSection.IconProperty)),
            tab.Bind(TabItem.IconTemplateProperty, section.GetObservable(ShellSection.IconTemplateProperty)),
            tab.Bind(AutomationProperties.NameProperty, section.GetObservable(AutomationProperties.NameProperty)),
            tab.Bind(IsEnabledProperty, section.GetObservable(TabbedPage.IsTabEnabledProperty))
        };
        if (ItemTemplate is { } itemTemplate)
        {
            tab.SetCurrentValue(TabItem.HeaderProperty, item);
            tab.SetCurrentValue(TabItem.HeaderTemplateProperty, itemTemplate);
        }
        else if (NavigationItemTemplate is { } navigationTemplate && item is not null)
        {
            tab.SetCurrentValue(TabItem.HeaderProperty, new ShellNavigationItem(item, section));
            tab.SetCurrentValue(TabItem.HeaderTemplateProperty, navigationTemplate);
        }
        else
        {
            tab.SetCurrentValue(TabItem.HeaderTemplateProperty, null);
            bindings.Add(tab.Bind(TabItem.HeaderProperty, section.GetObservable(ShellSection.HeaderProperty)));
        }

        _tabBindings.Add(tab, bindings.ToArray());
    }

    protected override void ClearContainerForItemOverride(Control element)
    {
        if (element is TabItem tab)
        {
            ClearTabBindings(tab);
        }

        base.ClearContainerForItemOverride(element);
    }

    private void ClearTabBindings(TabItem tab)
    {
        if (_tabBindings.Remove(tab, out var bindings))
        {
            foreach (var binding in bindings)
            {
                binding.Dispose();
            }
        }
    }

    private void OnItemsChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (_updatingItemsSource)
        {
            return;
        }

        RefreshSectionItems();
        var index = IndexOfSectionItem(_committedItem);
        UpdateSelectedSection(index >= 0 ? ItemsView[index] : SelectedItem);
        ApplyPendingActiveItem();
    }

    private void RefreshSectionItems()
    {
        if (_sections.Count > 0)
        {
            var retained = ItemsView.OfType<object>().ToHashSet(_sections.Comparer);
            foreach (var item in _sections.Keys.Where(item => !retained.Contains(item)).ToArray())
            {
                _sections.Remove(item);
            }
        }

        RefreshNavigationItems();
    }

    private void OnLostSelection(object? sender, EventArgs e)
    {
        // A collection change can drop the native index before it finishes updating the selection.
        if (!_updatingItemsSource && SelectedIndex < 0)
        {
            RestoreRetainedSelection();
        }
    }

    private void RestoreRetainedSelection(bool usePendingItem = false)
    {
        var index = IndexOfSectionItem(_committedItem);
        if (index < 0 && usePendingItem)
        {
            var pendingIndex = IndexOfSectionItem(_pendingActiveItem);
            if (pendingIndex >= 0 && ResolveSection(ItemsView[pendingIndex]) is { } section &&
                TabbedPage.GetIsTabEnabled(section))
            {
                index = pendingIndex;
                _pendingActiveItem = null;
            }
        }

        if (index >= 0 && index != SelectedIndex)
        {
            SetCurrentValue(SelectedIndexProperty, index);
        }
    }

    internal int IndexOfSectionItem(object? item)
    {
        if (item is not null)
        {
            for (var index = 0; index < ItemsView.Count; index++)
            {
                if (_sections.Comparer.Equals(ItemsView[index], item))
                {
                    return index;
                }
            }
        }

        return -1;
    }

    private void ApplyPendingActiveItem()
    {
        if (_updatingItemsSource || _pendingActiveItem is not { } item ||
            IndexOfSectionItem(item) < 0 || ResolveSection(item) is null)
        {
            return;
        }

        _pendingActiveItem = null;
        SelectRequestedItem(item);
    }

    private void RefreshNavigationItems()
    {
        var items = new List<ShellNavigationItem>(ItemsView.Count);
        foreach (var item in ItemsView)
        {
            if (item is not null && ResolveSection(item) is { } section)
            {
                items.Add(new ShellNavigationItem(item, section));
            }
        }

        if (_attachedSession is not null)
        {
            _selectionCommand.ObserveSections(items);
        }

        SetAndRaise(NavigationItemsProperty, ref _navigationItems, items.AsReadOnly());
        _selectionCommand.Invalidate();
    }

    internal ShellSection? ResolveSection(object? item)
    {
        if (item is ShellSection section)
        {
            return section;
        }

        if (item is null)
        {
            return null;
        }

        if (_sections.TryGetValue(item, out var cached))
        {
            return cached;
        }

        if (SectionTemplate is not { } template || !template.Match(item))
        {
            return null;
        }

        var created = template.Build(item) as ShellSection ?? throw new InvalidOperationException(InvalidSectionTemplate);
        created.DataContext = item;
        _sections.Add(item, created);
        return created;
    }

    private void UpdateSelectedSection() => UpdateSelectedSection(SelectedItem);

    private void UpdateSelectedSection(object? item)
    {
        SetAndRaise(SelectedSectionProperty, ref _selectedSection, ResolveSection(item));
        _attachedSession?.UpdateSelection();
    }

    private Dock FallbackTabStripPlacement => _fallbackTabStripPlacement;

    private void UpdatePlacement()
    {
        var placement = TabPlacement switch
        {
            TabPlacement.Bottom => Dock.Bottom,
            TabPlacement.Left => Dock.Left,
            TabPlacement.Right => Dock.Right,
            _ => Dock.Top
        };
        // Keep the original value source so styles and bindings applied by the app retain precedence.
        SetAndRaise(FallbackTabStripPlacementProperty, ref _fallbackTabStripPlacement, placement);
    }

    private void AttachSession()
    {
        var session = Session ?? _defaultSession;
        session.Attach(this);
        var previous = _attachedSession;
        _attachedSession = session;
        if (previous is not null && !ReferenceEquals(previous, session))
        {
            previous.Navigation.Changed -= OnNavigationChanged;
            previous.Detach(this);
        }

        if (ReferenceEquals(_attachedSession, session))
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
            _attachedSession?.Overlays.TryDismissTop() == true)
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

    private TabPlacement ResolvePlacement(TabPlacement placement)
    {
        if (!IsAdaptive)
        {
            return placement;
        }

        return Bounds.Width >= WideLayoutMinWidth ? TabPlacement.Left : TabPlacement.Bottom;
    }

    private sealed class SelectionCommand : ICommand
    {
        private readonly AppShell _shell;
        private readonly HashSet<ShellSection> _observedSections = new(ReferenceEqualityComparer.Instance);

        public SelectionCommand(AppShell shell)
        {
            _shell = shell;
        }

        public event EventHandler? CanExecuteChanged;

        public void ObserveSections(IReadOnlyList<ShellNavigationItem> items)
        {
            foreach (var section in _observedSections)
            {
                section.PropertyChanged -= OnSectionPropertyChanged;
            }

            _observedSections.Clear();
            foreach (var item in items)
            {
                if (_observedSections.Add(item.Section))
                {
                    item.Section.PropertyChanged += OnSectionPropertyChanged;
                }
            }
        }

        public void Invalidate() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);

        public bool CanExecute(object? parameter) => parameter is not null && _shell.IndexOfSectionItem(parameter) >= 0 &&
            _shell.ResolveSection(parameter) is { } section && TabbedPage.GetIsTabEnabled(section);

        public void Execute(object? parameter)
        {
            if (parameter is not null && CanExecute(parameter))
            {
                _shell.SelectRequestedItem(parameter, reselect: true);
            }
        }

        private void OnSectionPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs args)
        {
            if (args.Property == TabbedPage.IsTabEnabledProperty)
            {
                Invalidate();
                _shell._attachedSession?.OnSectionAvailabilityChanged();
            }
        }
    }

    private sealed class SectionItemComparer : IEqualityComparer<object>
    {
        public new bool Equals(object? left, object? right) => ReferenceEquals(left, right) ||
            left is ValueType && left.Equals(right);

        public int GetHashCode(object item) => item is ValueType ? item.GetHashCode() : RuntimeHelpers.GetHashCode(item);
    }

    private sealed class NavigationBackCommand : ICommand
    {
        private readonly AppShell _shell;
        private bool _executing;

        public NavigationBackCommand(AppShell shell)
        {
            _shell = shell;
        }

        public event EventHandler? CanExecuteChanged;
        public bool IsExecuting => _executing;
        public bool CanExecute(object? parameter) => !_executing && _shell.ShellNavigation.CanGoBack;

        public async void Execute(object? parameter)
        {
            if (!CanExecute(parameter))
            {
                return;
            }

            _executing = true;
            Invalidate();
            try
            {
                await _shell.ShellNavigation.GoBackAsync();
            }
            catch (Exception exception)
            {
                _shell.NavigationFailed?.Invoke(_shell, exception);
            }
            finally
            {
                _executing = false;
                Invalidate();
            }
        }

        public void Invalidate() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
    }
}

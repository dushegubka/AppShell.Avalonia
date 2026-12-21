namespace AppShell.Avalonia.Overlays.Hosting;

using global::AppShell.Avalonia.Navigation.Regions;
using System.Collections.ObjectModel;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Metadata;
using global::Avalonia.Controls.Platform;
using global::Avalonia.Controls.Presenters;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Controls.Templates;
using global::Avalonia.Input;
using global::Avalonia.Interactivity;
using global::Avalonia.Layout;
using global::Avalonia.Logging;
using global::Avalonia.Media;
using global::Avalonia.Styling;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Navigation.Session;
using global::AppShell.Avalonia.Overlays.BottomSheets;
using global::AppShell.Avalonia.Overlays.Dismissal;
using global::AppShell.Avalonia.Overlays.Modals;
using global::AppShell.Avalonia.Overlays.Popups;
using global::AppShell.Avalonia.Overlays.Results;
using global::AppShell.Avalonia.Overlays.Toasts;
using global::AppShell.Avalonia.Overlays.Toasts.Plans;
using global::AppShell.Avalonia.Overlays.Toasts.Stack;

/// <summary>Hosts independent overlay presentations for one shell session.</summary>
/// <remarks>Custom templates can omit the drawer when no bottom sheets are used, and the parent
/// presenter when no child dialog keeps its parent visible. Bind SafeAreaPadding, provide a focusable
/// surface and mark the surface and backdrop with Modal.IsSurface and Modal.IsBackdrop.</remarks>
[TemplatePart(BottomSheetDrawerPart, typeof(DrawerPage), IsRequired = false)]
[TemplatePart(ParentDialogPresenterPart, typeof(ContentPresenter), IsRequired = false)]
public sealed class AppShellOverlayHost : ContentControl
{
    private const string OwnerConflict =
        "AppShellOverlayHost has both Session and Region. Region takes precedence. Set only one of these properties.";

    /// <summary>The optional DrawerPage that presents bottom sheets.</summary>
    /// <remarks>Place it directly inside an InputPaneAwareDecorator with Behavior set to Resize
    /// to resize the bottom sheet viewport for the on-screen keyboard.</remarks>
    public const string BottomSheetDrawerPart = "PART_BottomSheetDrawer";

    public const string ParentDialogPresenterPart = "PART_ParentDialogPresenter";

    public static readonly StyledProperty<AppShellSession?> SessionProperty =
        AvaloniaProperty.Register<AppShellOverlayHost, AppShellSession?>(nameof(Session));

    /// <summary>Scope overlays to a region. Use either Region or the window Session.</summary>
    public static readonly StyledProperty<NavigationRegion?> RegionProperty =
        AvaloniaProperty.Register<AppShellOverlayHost, NavigationRegion?>(nameof(Region));

    public static readonly StyledProperty<IDataTemplate?> DialogTemplateProperty =
        AvaloniaProperty.Register<AppShellOverlayHost, IDataTemplate?>(nameof(DialogTemplate));

    public static readonly StyledProperty<IDataTemplate?> BottomSheetTemplateProperty =
        AvaloniaProperty.Register<AppShellOverlayHost, IDataTemplate?>(nameof(BottomSheetTemplate));

    public static readonly StyledProperty<bool> ShowBottomSheetHandleProperty =
        AvaloniaProperty.Register<AppShellOverlayHost, bool>(nameof(ShowBottomSheetHandle));

    public static readonly StyledProperty<ControlTheme?> BottomSheetHandleThemeProperty =
        AvaloniaProperty.Register<AppShellOverlayHost, ControlTheme?>(nameof(BottomSheetHandleTheme));

    /// <summary>Maximum waiting dialogs and sheets, excluding the active form and its children.</summary>
    public static readonly StyledProperty<int> MaxPendingModalsProperty =
        AvaloniaProperty.Register<AppShellOverlayHost, int>(nameof(MaxPendingModals), 64,
            validate: static limit => limit >= 0);

    /// <summary>Maximum waiting requests, including those waiting for a custom plan. Defaults to 64.</summary>
    public static readonly StyledProperty<int> MaxPendingToastsProperty =
        AvaloniaProperty.Register<AppShellOverlayHost, int>(nameof(MaxPendingToasts), 64,
            validate: static limit => limit >= 0);

    public static readonly StyledProperty<int?> MaxVisibleToastsProperty =
        AvaloniaProperty.Register<AppShellOverlayHost, int?>(nameof(MaxVisibleToasts),
            validate: static limit => limit is null or >= 0);

    public static readonly StyledProperty<int?> MaxVisibleInteractiveToastsProperty =
        AvaloniaProperty.Register<AppShellOverlayHost, int?>(nameof(MaxVisibleInteractiveToasts),
            validate: static limit => limit is null or >= 0);

    public static readonly StyledProperty<IToastStackPolicy> ToastStackPolicyProperty =
        AvaloniaProperty.Register<AppShellOverlayHost, IToastStackPolicy>(nameof(ToastStackPolicy),
            ToastStackPolicies.InteractiveFirst, validate: static policy =>
                (policy is IToastOrderPolicy) != (policy is IToastPlanPolicy));

    public static readonly StyledProperty<ToastCorner> ToastCornerProperty =
        AvaloniaProperty.Register<AppShellOverlayHost, ToastCorner>(nameof(ToastCorner));

    public static readonly StyledProperty<Point?> ToastStackPositionProperty =
        AvaloniaProperty.Register<AppShellOverlayHost, Point?>(nameof(ToastStackPosition),
            validate: static position =>
                position is not { } point || double.IsFinite(point.X) && double.IsFinite(point.Y));

    public static readonly DirectProperty<AppShellOverlayHost, ITransform?> ToastStackTransformProperty =
        AvaloniaProperty.RegisterDirect<AppShellOverlayHost, ITransform?>(nameof(ToastStackTransform),
            host => host.ToastStackTransform);

    public static readonly StyledProperty<IDataTemplate?> ToastTemplateProperty =
        AvaloniaProperty.Register<AppShellOverlayHost, IDataTemplate?>(nameof(ToastTemplate));

    public static readonly StyledProperty<IDataTemplate?> PopupTemplateProperty =
        AvaloniaProperty.Register<AppShellOverlayHost, IDataTemplate?>(nameof(PopupTemplate));

    public static readonly StyledProperty<bool> ApplySafeAreaPaddingProperty =
        AvaloniaProperty.Register<AppShellOverlayHost, bool>(nameof(ApplySafeAreaPadding));

    public static readonly DirectProperty<AppShellOverlayHost, Thickness> SafeAreaPaddingProperty =
        AvaloniaProperty.RegisterDirect<AppShellOverlayHost, Thickness>(nameof(SafeAreaPadding),
            host => host.SafeAreaPadding);

    public static readonly AttachedProperty<OverlayPresentation?> PresentationContentProperty =
        AvaloniaProperty.RegisterAttached<AppShellOverlayHost, Decorator, OverlayPresentation?>("PresentationContent");

    /// <summary>Identifies the control for a popup. Accepts a literal, a static PopupAnchorId or a binding.</summary>
    public static readonly AttachedProperty<PopupAnchorId?> PopupAnchorProperty =
        AvaloniaProperty.RegisterAttached<AppShellOverlayHost, Control, PopupAnchorId?>("PopupAnchor",
            validate: IsValidPopupAnchor,
            coerce: static (_, id) => IsValidPopupAnchor(id) ? id : null);

    public static readonly DirectProperty<AppShellOverlayHost, OverlayPresentation?> DialogProperty =
        AvaloniaProperty.RegisterDirect<AppShellOverlayHost, OverlayPresentation?>(nameof(Dialog), host => host.Dialog);

    public static readonly DirectProperty<AppShellOverlayHost, OverlayPresentation?> BottomSheetProperty =
        AvaloniaProperty.RegisterDirect<AppShellOverlayHost, OverlayPresentation?>(nameof(BottomSheet),
            host => host.BottomSheet);

    public static readonly DirectProperty<AppShellOverlayHost, bool> HasModalProperty =
        AvaloniaProperty.RegisterDirect<AppShellOverlayHost, bool>(nameof(HasModal), host => host.HasModal);

    public static readonly DirectProperty<AppShellOverlayHost, bool> IsContentBlockedProperty =
        AvaloniaProperty.RegisterDirect<AppShellOverlayHost, bool>(nameof(IsContentBlocked),
            host => host.IsContentBlocked);

    public static readonly DirectProperty<AppShellOverlayHost, bool> HasDialogProperty =
        AvaloniaProperty.RegisterDirect<AppShellOverlayHost, bool>(nameof(HasDialog), host => host.HasDialog);

    public static readonly DirectProperty<AppShellOverlayHost, ReadOnlyObservableCollection<OverlayPresentation>>
        ToastsProperty =
            AvaloniaProperty.RegisterDirect<AppShellOverlayHost, ReadOnlyObservableCollection<OverlayPresentation>>(
                nameof(Toasts), host => host.Toasts);

    public static readonly DirectProperty<AppShellOverlayHost, ReadOnlyObservableCollection<OverlayPresentation>>
        CornerToastsProperty =
            AvaloniaProperty.RegisterDirect<AppShellOverlayHost, ReadOnlyObservableCollection<OverlayPresentation>>(
                nameof(CornerToasts), host => host.CornerToasts);

    public static readonly DirectProperty<AppShellOverlayHost, ReadOnlyObservableCollection<OverlayPresentation>>
        PositionedToastsProperty =
            AvaloniaProperty.RegisterDirect<AppShellOverlayHost, ReadOnlyObservableCollection<OverlayPresentation>>(
                nameof(PositionedToasts), host => host.PositionedToasts);

    public static readonly StyledProperty<bool> PauseToastsOnHoverProperty =
        AvaloniaProperty.Register<AppShellOverlayHost, bool>(nameof(PauseToastsOnHover));

    public static readonly AttachedProperty<ToastSwipeDirection> ToastSwipeDirectionProperty =
        AvaloniaProperty.RegisterAttached<AppShellOverlayHost, Control, ToastSwipeDirection>(
            nameof(ToastSwipeDirection));

    public static readonly StyledProperty<BottomSheetSizing> BottomSheetSizingProperty =
        AvaloniaProperty.Register<AppShellOverlayHost, BottomSheetSizing>(nameof(BottomSheetSizing));

    public static readonly StyledProperty<double> MaxBottomSheetWidthProperty =
        AvaloniaProperty.Register<AppShellOverlayHost, double>(nameof(MaxBottomSheetWidth), double.PositiveInfinity,
            validate: static width => width > 0);

    public static readonly StyledProperty<HorizontalAlignment> BottomSheetHorizontalAlignmentProperty =
        AvaloniaProperty.Register<AppShellOverlayHost, HorizontalAlignment>(nameof(BottomSheetHorizontalAlignment),
            validate: static alignment => Enum.IsDefined(alignment));

    public static readonly StyledProperty<double> MaxBottomSheetHeightProperty =
        AvaloniaProperty.Register<AppShellOverlayHost, double>(nameof(MaxBottomSheetHeight), double.PositiveInfinity,
            validate: static height => height > 0);

    public static readonly AttachedProperty<bool> IsBottomSheetResizeHandleProperty =
        AvaloniaProperty.RegisterAttached<AppShellOverlayHost, Thumb, bool>("IsBottomSheetResizeHandle");

    public static readonly StyledProperty<BottomSheetScrollMode> BottomSheetScrollModeProperty =
        AvaloniaProperty.Register<AppShellOverlayHost, BottomSheetScrollMode>(nameof(BottomSheetScrollMode));

    public static readonly AttachedProperty<bool> IsSheetScrollProperty =
        AvaloniaProperty.RegisterAttached<AppShellOverlayHost, ScrollViewer, bool>("IsSheetScroll", inherits: true);

    public static readonly DirectProperty<AppShellOverlayHost, OverlayPresentation?> ParentDialogProperty =
        AvaloniaProperty.RegisterDirect<AppShellOverlayHost, OverlayPresentation?>(
            nameof(ParentDialog), host => host.ParentDialog);

    private TopLevel? _backHost;
    private IInsetsManager? _insets;
    private bool _inputPaneReportedOpen;
    private bool _inputPaneCheckPending;
    private bool _ownerConflictCheckPending;
    private bool _ownerConflictReported;
    private Thickness _safeAreaPadding;
    private ITransform? _toastStackTransform;
    private OverlayPresentation? _parentDialog;

    internal OverlayServices? Services { get; private set; }
    internal bool HasParentDialogPresenter { get; private set; }
    internal ModalStack Modals { get; }
    internal PopupController Popups { get; }
    internal SheetDrawer Drawer { get; }
    internal SheetResize Resize { get; }
    internal ModalInput Input { get; }
    internal ToastStack Stack { get; }
    internal ToastOrdering Ordering { get; }
    internal ToastPlans Plans { get; }

    static AppShellOverlayHost()
    {
        PresentationContentProperty.Changed.AddClassHandler<Decorator>(PresentationMount.OnPresentationContentChanged);
        SwipeGestureEvent.AddClassHandler<DrawerPage>(ModalInput.OnModalSwipe);
        ScrollGestureEvent.AddClassHandler<ScrollContentPresenter>(SheetResize.OnSheetScroll);
        ToastSwipeDirectionProperty.Changed.AddClassHandler<ContentPresenter>(ToastSwipe.UpdateToastSwipe);
    }

    public AppShellOverlayHost()
    {
        Modals = new ModalStack(this);
        Popups = new PopupController(this);
        Drawer = new SheetDrawer(this);
        Resize = new SheetResize(this);
        Input = new ModalInput(this);
        Stack = new ToastStack(this);
        Ordering = new ToastOrdering(this);
        Plans = new ToastPlans(this);

        AddHandler(Thumb.DragStartedEvent, Resize.OnSheetDragStarted);
        AddHandler(Thumb.DragDeltaEvent, Resize.OnSheetDragDelta);
        AddHandler(Thumb.DragCompletedEvent, Resize.OnSheetDragCompleted);
        AddHandler(KeyDownEvent, Resize.OnSheetResizeKeyDown);
        AddHandler(KeyDownEvent, Input.OnDrawerKeyDown, RoutingStrategies.Tunnel);
        AddHandler(PointerPressedEvent, Input.OnModalPointerPressed, RoutingStrategies.Tunnel);
        AddHandler(PointerReleasedEvent, Input.OnModalPointerReleased, RoutingStrategies.Tunnel);
        AddHandler(TappedEvent, Input.OnModalTapped, RoutingStrategies.Bubble);
    }

    /// <summary>Session that owns window-level overlays. Assign the same explicit session to the shell
    /// to share navigation and overlays.</summary>
    /// <remarks>Set either <see cref="Session"/> or <see cref="Region"/>. When both values persist after
    /// bindings update, the host uses <see cref="Region"/> and emits an Avalonia warning.</remarks>
    public AppShellSession? Session
    {
        get => GetValue(SessionProperty);
        set => SetValue(SessionProperty, value);
    }

    /// <summary>Region that owns local overlays. Use this in a region-level overlay host.</summary>
    public NavigationRegion? Region
    {
        get => GetValue(RegionProperty);
        set => SetValue(RegionProperty, value);
    }

    internal NavigationContext? Owner => Region?.Session ?? Session?.Context;

    public IDataTemplate? DialogTemplate
    {
        get => GetValue(DialogTemplateProperty);
        set => SetValue(DialogTemplateProperty, value);
    }

    public IDataTemplate? BottomSheetTemplate
    {
        get => GetValue(BottomSheetTemplateProperty);
        set => SetValue(BottomSheetTemplateProperty, value);
    }

    /// <summary>Shows the visual handle in the default bottom sheet template.</summary>
    public bool ShowBottomSheetHandle
    {
        get => GetValue(ShowBottomSheetHandleProperty);
        set => SetValue(ShowBottomSheetHandleProperty, value);
    }

    /// <summary>Styles the border used as the default bottom sheet handle.</summary>
    public ControlTheme? BottomSheetHandleTheme
    {
        get => GetValue(BottomSheetHandleThemeProperty);
        set => SetValue(BottomSheetHandleThemeProperty, value);
    }

    /// <summary>Maximum waiting top-level modals. Zero rejects overlapping requests.
    /// Full queues return QueueFull before content creation. Does not evict existing requests.</summary>
    public int MaxPendingModals
    {
        get => GetValue(MaxPendingModalsProperty);
        set => SetValue(MaxPendingModalsProperty, value);
    }

    /// <summary>Maximum waiting toasts, including requests waiting for a custom plan. Defaults to 64.
    /// New requests that exceed the capacity finish with <see cref="OverlayDismissal.QueueFull"/>.
    /// If limits shrink, the newest excess waiting requests complete with QueueFull.</summary>
    /// <remarks>Set <see cref="MaxVisibleToasts"/> and <see cref="MaxVisibleInteractiveToasts"/>
    /// to bound the number of toasts displayed at the same time.</remarks>
    public int MaxPendingToasts
    {
        get => GetValue(MaxPendingToastsProperty);
        set => SetValue(MaxPendingToastsProperty, value);
    }

    /// <summary>Maximum visible toasts across the host, including positioned and interactive toasts.
    /// The default value of null removes this limit. Zero prevents any toast from becoming visible.</summary>
    public int? MaxVisibleToasts
    {
        get => GetValue(MaxVisibleToastsProperty);
        set => SetValue(MaxVisibleToastsProperty, value);
    }

    /// <summary>Maximum visible interactive toasts within <see cref="MaxVisibleToasts"/>.
    /// The default value of null applies only the overall limit. Zero prevents interactive toasts from becoming visible.</summary>
    public int? MaxVisibleInteractiveToasts
    {
        get => GetValue(MaxVisibleInteractiveToastsProperty);
        set => SetValue(MaxVisibleInteractiveToastsProperty, value);
    }

    /// <summary>Chooses the order or display plan for toasts. Defaults to
    /// <see cref="ToastStackPolicies.InteractiveFirst"/>.</summary>
    /// <remarks>Use <see cref="ToastStackPolicies.OrderBy"/> to reorder every supplied toast.
    /// Use <see cref="ToastStackPolicies.Custom"/> to select, defer or dismiss toasts, including background decisions.</remarks>
    public IToastStackPolicy ToastStackPolicy
    {
        get => GetValue(ToastStackPolicyProperty);
        set => SetValue(ToastStackPolicyProperty, value);
    }

    public ToastCorner ToastCorner
    {
        get => GetValue(ToastCornerProperty);
        set => SetValue(ToastCornerProperty, value);
    }

    /// <summary>Overrides the corner with a position relative to the host's top-left safe-area corner.</summary>
    public Point? ToastStackPosition
    {
        get => GetValue(ToastStackPositionProperty);
        set => SetValue(ToastStackPositionProperty, value);
    }

    /// <summary>The translation applied to the toast stack for its custom position.</summary>
    public ITransform? ToastStackTransform => _toastStackTransform;

    public IDataTemplate? ToastTemplate
    {
        get => GetValue(ToastTemplateProperty);
        set => SetValue(ToastTemplateProperty, value);
    }

    public IDataTemplate? PopupTemplate
    {
        get => GetValue(PopupTemplateProperty);
        set => SetValue(PopupTemplateProperty, value);
    }

    /// <summary>Applies platform insets when the application manages safe areas itself.</summary>
    public bool ApplySafeAreaPadding
    {
        get => GetValue(ApplySafeAreaPaddingProperty);
        set => SetValue(ApplySafeAreaPaddingProperty, value);
    }

    public Thickness SafeAreaPadding => _safeAreaPadding;

    public OverlayPresentation? Dialog => Modals.Surface == ModalSurface.Dialog ? Modals.Current : null;

    public OverlayPresentation? BottomSheet => Modals.Surface == ModalSurface.BottomSheet ? Modals.Current : null;

    public bool HasDialog => Dialog is not null;

    public bool HasModal => Modals.Current is not null;

    /// <summary>Whether the current presentation blocks input to the host content.</summary>
    public bool IsContentBlocked => Modals.Surface is ModalSurface.Dialog or ModalSurface.BottomSheet;

    internal bool HasDismissibleOverlay => Input.TopDismissibleOverlay is not null;

    public ReadOnlyObservableCollection<OverlayPresentation> Toasts => Stack.Toasts;

    public ReadOnlyObservableCollection<OverlayPresentation> CornerToasts => Stack.CornerToasts;

    public ReadOnlyObservableCollection<OverlayPresentation> PositionedToasts => Stack.PositionedToasts;

    /// <summary>Pause a timed toast during pointer hover. Defaults to false.</summary>
    /// <remarks>Only the hovered toast pauses. Leaving it or disabling the option resumes the remaining
    /// visible time. A duration supplied by UpdateAsync replaces that time even during a pause.
    /// Queued and non-expiring toasts are unaffected. For custom host templates, use ItemsControl
    /// with Toasts, CornerToasts or PositionedToasts and the standard ContentPresenter containers.</remarks>
    public bool PauseToastsOnHover
    {
        get => GetValue(PauseToastsOnHoverProperty);
        set => SetValue(PauseToastsOnHoverProperty, value);
    }

    public ToastSwipeDirection ToastSwipeDirection
    {
        get => GetValue(ToastSwipeDirectionProperty);
        set => SetValue(ToastSwipeDirectionProperty, value);
    }

    public static ToastSwipeDirection GetToastSwipeDirection(Control control) =>
        control.GetValue(ToastSwipeDirectionProperty);

    public static void SetToastSwipeDirection(Control control, ToastSwipeDirection direction) =>
        control.SetValue(ToastSwipeDirectionProperty, direction);

    /// <summary>Recalculates the display plan when application state used by the policy changes.</summary>
    public void RefreshToastStackPolicy()
    {
        Dispatcher.UIThread.VerifyAccess();
        Plans.Scheduler?.Refresh();
    }

    public BottomSheetSizing BottomSheetSizing
    {
        get => GetValue(BottomSheetSizingProperty);
        set => SetValue(BottomSheetSizingProperty, value);
    }

    /// <summary>Maximum width of the bottom sheet in DIP. Must be positive.
    /// The default, positive infinity, lets the sheet fill the available width.</summary>
    /// <remarks>The limit applies to the panel, including its handle, and leaves the backdrop full size.
    /// A custom host template can bind this to Drawer.MaxWidth on the bottom drawer.</remarks>
    public double MaxBottomSheetWidth
    {
        get => GetValue(MaxBottomSheetWidthProperty);
        set => SetValue(MaxBottomSheetWidthProperty, value);
    }

    /// <summary>Positions the bottom sheet within the available width. The default is Stretch,
    /// which centers the panel when its maximum width is smaller than the host.</summary>
    public HorizontalAlignment BottomSheetHorizontalAlignment
    {
        get => GetValue(BottomSheetHorizontalAlignmentProperty);
        set => SetValue(BottomSheetHorizontalAlignmentProperty, value);
    }

    public double MaxBottomSheetHeight
    {
        get => GetValue(MaxBottomSheetHeightProperty);
        set => SetValue(MaxBottomSheetHeightProperty, value);
    }

    public static bool GetIsBottomSheetResizeHandle(Thumb thumb) => thumb.GetValue(IsBottomSheetResizeHandleProperty);

    public static void SetIsBottomSheetResizeHandle(Thumb thumb, bool value) =>
        thumb.SetValue(IsBottomSheetResizeHandleProperty, value);

    public BottomSheetScrollMode BottomSheetScrollMode
    {
        get => GetValue(BottomSheetScrollModeProperty);
        set => SetValue(BottomSheetScrollModeProperty, value);
    }

    public static bool GetIsSheetScroll(ScrollViewer viewer) => viewer.GetValue(IsSheetScrollProperty);

    public static void SetIsSheetScroll(ScrollViewer viewer, bool value) =>
        viewer.SetValue(IsSheetScrollProperty, value);

    /// <summary>The inactive parent dialog to render behind the current modal.</summary>
    public OverlayPresentation? ParentDialog => _parentDialog;

    /// <summary>Gets the presentation mounted in a decorator that can move with an adaptive dialog.</summary>
    public static OverlayPresentation? GetPresentationContent(Decorator owner) =>
        owner.GetValue(PresentationContentProperty);

    public static void SetPresentationContent(Decorator owner, OverlayPresentation? presentation) =>
        owner.SetValue(PresentationContentProperty, presentation);

    public static PopupAnchorId? GetPopupAnchor(Control control) => control.GetValue(PopupAnchorProperty);

    public static void SetPopupAnchor(Control control, PopupAnchorId? id) => control.SetValue(PopupAnchorProperty, id);

    private static bool IsValidPopupAnchor(PopupAnchorId? id) =>
        id is not { } anchor || !string.IsNullOrWhiteSpace(anchor.Value);

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        Drawer.DisconnectDrawer();
        base.OnApplyTemplate(e);
        if (PauseToastsOnHover)
        {
            ToastHover.Update(this);
        }

        var parentPresenter = e.NameScope.Find<ContentPresenter>(ParentDialogPresenterPart);
        HasParentDialogPresenter = parentPresenter is not null;
        if (parentPresenter is not null)
        {
            parentPresenter.SetValue(IsEnabledProperty, false);
            parentPresenter.SetValue(IsHitTestVisibleProperty, false);
        }

        UpdateParentDialog(Modals.Current);
        Drawer.Connect(e.NameScope.Find<DrawerPage>(BottomSheetDrawerPart));

        if (Modals.Current is { } modal && ModalStack.IsAdaptive(modal))
        {
            Modals.UpdateAdaptiveModal(modal);
        }
        else if (Drawer.BottomSheetDrawer is null && BottomSheet is { } sheet)
        {
            sheet.Dismiss(OverlayDismissal.HostClosed);
        }
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        Connect(Owner?.Overlays);
        QueueOwnerConflictCheck();
        _backHost = TopLevel.GetTopLevel(this);
        if (_backHost is { } topLevel)
        {
            topLevel.BackRequested += Input.OnBackRequested;
        }

        _insets = _backHost?.InsetsManager;
        if (_insets is { } insets)
        {
            insets.SafeAreaChanged += OnSafeAreaChanged;
            if (_backHost?.InputPane is { } pane)
            {
                _inputPaneReportedOpen = pane.State == InputPaneState.Open;
                pane.StateChanged += OnInputPaneChanged;
            }
        }

        UpdateSafeArea();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        if (_insets is { } insets)
        {
            insets.SafeAreaChanged -= OnSafeAreaChanged;
            if (_backHost?.InputPane is { } pane)
            {
                pane.StateChanged -= OnInputPaneChanged;
            }

            _inputPaneReportedOpen = false;
            _insets = null;
        }

        UpdateSafeArea();
        if (_backHost is { } topLevel)
        {
            topLevel.BackRequested -= Input.OnBackRequested;
            _backHost = null;
        }

        Connect(null);
        _ownerConflictReported = false;
        Drawer.ClearDrawerContent();
        base.OnDetachedFromVisualTree(e);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if ((change.Property == SessionProperty || change.Property == RegionProperty) && this.IsAttachedToVisualTree())
        {
            Connect(Owner?.Overlays);
            QueueOwnerConflictCheck();
        }
        else if (change.Property == ApplySafeAreaPaddingProperty)
        {
            UpdateSafeArea();
        }
        else if (change.Property == BottomSheetSizingProperty || change.Property == MaxBottomSheetHeightProperty)
        {
            Drawer.RefreshSheetMeasure();
        }
        else if (change.Property == PauseToastsOnHoverProperty)
        {
            ToastHover.Update(this);
        }
        else if (change.Property == ToastStackPolicyProperty)
        {
            Plans.ChangeToastPolicy(previous: change.OldValue as IToastStackPolicy);
        }
        else if (change.Property == MaxPendingToastsProperty || change.Property == MaxVisibleToastsProperty ||
                 change.Property == MaxVisibleInteractiveToastsProperty)
        {
            Ordering.UpdateVisibleToasts();
        }
        else if (change.Property == ToastStackPositionProperty)
        {
            var position = ToastStackPosition;
            SetAndRaise(ToastStackTransformProperty, ref _toastStackTransform,
                position is { } point ? new TranslateTransform(point.X, point.Y) : null);
            PseudoClasses.Set(":positioned-toast-stack", ToastStackPosition.HasValue);
        }
        else if (change.Property == BoundsProperty && Modals.Current is { } modal && ModalStack.IsAdaptive(modal))
        {
            Modals.UpdateAdaptiveModal(modal);
        }
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (Input.DismissTarget is not null)
        {
            Input.OnModalKeyDown(this, e);
        }
        else if (!e.Handled && e.Key == Key.Escape && e.KeyModifiers == KeyModifiers.None && TryDismissTop())
        {
            e.Handled = true;
        }

        base.OnKeyDown(e);
    }

    private void OnInputPaneChanged(object? sender, InputPaneStateEventArgs e) =>
        _inputPaneReportedOpen = e.NewState == InputPaneState.Open;

    private void OnSafeAreaChanged(object? sender, SafeAreaChangedArgs e)
    {
        UpdateSafeArea();
        if (_inputPaneReportedOpen && !_inputPaneCheckPending && SheetViewport is not null)
        {
            // Android can publish the final insets before starting the keyboard animation.
            // Let the native decorator handle that animation whenever it is delivered.
            _inputPaneCheckPending = true;
            Dispatcher.UIThread.Post(RecoverMissingPaneClose, DispatcherPriority.Loaded);
        }
    }

    private InputPaneAwareDecorator? SheetViewport =>
        Drawer.BottomSheetDrawer?.GetVisualParent() is InputPaneAwareDecorator
        {
            Behavior: InputPaneAwareBehavior.Resize
        } viewport
            ? viewport
            : null;

    private void RecoverMissingPaneClose()
    {
        _inputPaneCheckPending = false;
        if (!_inputPaneReportedOpen ||
            _backHost?.InputPane is not { State: InputPaneState.Closed, OccludedRect.Height: 0 })
        {
            return;
        }

        _inputPaneReportedOpen = false;
        if (SheetViewport is { } decorator)
        {
            // The native target can already be nonzero before the first frame updates Padding.
            decorator.Behavior = InputPaneAwareBehavior.None;
            decorator.Behavior = InputPaneAwareBehavior.Resize;
        }
    }

    private void UpdateSafeArea() =>
        SetAndRaise(SafeAreaPaddingProperty, ref _safeAreaPadding,
            ApplySafeAreaPadding ? _insets?.SafeAreaPadding ?? default : default);

    internal bool TryDismissTop() => Input.TryDismissTop();

    private bool HasOwnerConflict => Session is not null && Region is not null;

    private void QueueOwnerConflictCheck()
    {
        if (_ownerConflictCheckPending || HasOwnerConflict == _ownerConflictReported)
        {
            return;
        }

        _ownerConflictCheckPending = true;
        Dispatcher.UIThread.Post(CheckOwnerConflict, DispatcherPriority.Background);
    }

    private void CheckOwnerConflict()
    {
        _ownerConflictCheckPending = false;
        if (!this.IsAttachedToVisualTree())
        {
            return;
        }

        var hadConflict = _ownerConflictReported;
        _ownerConflictReported = HasOwnerConflict;
        if (_ownerConflictReported && !hadConflict)
        {
            Logger.TryGet(LogEventLevel.Warning, LogArea.Control)?.Log(this, OwnerConflict);
        }
    }

    private void Connect(OverlayServices? services)
    {
        var previous = Services;
        if (ReferenceEquals(previous, services))
        {
            return;
        }

        services?.Attach(this);
        Services = services;
        previous?.Detach(this);
    }

    internal void NotifyModalChanged(OverlayPresentation? previousDialog, OverlayPresentation? previousSheet,
        bool wasContentBlocked, bool hadModal)
    {
        if (!ReferenceEquals(previousDialog, Dialog))
        {
            // Hide the dialog while its editor still belongs to the window. Avalonia
            // can then clear the focus scope's remembered element before detachment.
            var hadDialog = previousDialog is not null;
            if (hadDialog != HasDialog)
            {
                RaisePropertyChanged(HasDialogProperty, hadDialog, HasDialog);
            }

            RaisePropertyChanged(DialogProperty, previousDialog, Dialog);
        }

        if (!ReferenceEquals(previousSheet, BottomSheet))
        {
            RaisePropertyChanged(BottomSheetProperty, previousSheet, BottomSheet);
            Drawer.UpdateDrawer();
        }

        if (wasContentBlocked != IsContentBlocked)
        {
            RaisePropertyChanged(IsContentBlockedProperty, wasContentBlocked, IsContentBlocked);
        }

        if (hadModal != HasModal)
        {
            RaisePropertyChanged(HasModalProperty, hadModal, HasModal);
            Services?.NotifyChanged();
        }
    }

    internal void UpdateParentDialog(OverlayPresentation? modal)
    {
        var parent = HasParentDialogPresenter && modal?.Modal.ParentVisibility == ParentModalVisibility.KeepVisible
            ? modal.Modal.Parent
            : null;
        SetAndRaise(ParentDialogProperty, ref _parentDialog, parent);
    }
}

namespace AppShell.Avalonia.Overlays;
using global::AppShell.Avalonia.Navigation;

using System.Collections.ObjectModel;
using System.ComponentModel;
using global::Avalonia;
using global::Avalonia.Automation;
using global::Avalonia.Automation.Peers;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Platform;
using global::Avalonia.Controls.Presenters;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Controls.Templates;
using global::Avalonia.Input;
using global::Avalonia.Interactivity;
using global::Avalonia.Logging;
using global::Avalonia.Media;
using global::Avalonia.Styling;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;

/// <summary>Hosts independent overlay presentations for one shell session.</summary>
public sealed partial class AppShellOverlayHost : ContentControl
{
    private const string BottomSheetDrawerPart = "PART_BottomSheetDrawer";
    private const string NativeDrawerPanePart = "PART_PaneRoot";
    private const string InvalidToastOrder = "A toast policy must return each supplied toast exactly once.";
    private const string MissingBottomSheetDrawer = "Bottom sheets require a DrawerPage named PART_BottomSheetDrawer in the overlay host template.";

    public static readonly StyledProperty<AppShellSession?> SessionProperty =
        AvaloniaProperty.Register<AppShellOverlayHost, AppShellSession?>(nameof(Session));
    public static readonly StyledProperty<IDataTemplate?> DialogTemplateProperty =
        AvaloniaProperty.Register<AppShellOverlayHost, IDataTemplate?>(nameof(DialogTemplate));
    public static readonly StyledProperty<IDataTemplate?> BottomSheetTemplateProperty =
        AvaloniaProperty.Register<AppShellOverlayHost, IDataTemplate?>(nameof(BottomSheetTemplate));
    public static readonly StyledProperty<bool> ShowBottomSheetHandleProperty =
        AvaloniaProperty.Register<AppShellOverlayHost, bool>(nameof(ShowBottomSheetHandle));
    public static readonly StyledProperty<ControlTheme?> BottomSheetHandleThemeProperty =
        AvaloniaProperty.Register<AppShellOverlayHost, ControlTheme?>(nameof(BottomSheetHandleTheme));
    public static readonly StyledProperty<int?> MaxVisibleToastsProperty =
        AvaloniaProperty.Register<AppShellOverlayHost, int?>(nameof(MaxVisibleToasts),
            validate: static limit => limit is null or >= 0);
    public static readonly StyledProperty<int?> MaxVisibleInteractiveToastsProperty =
        AvaloniaProperty.Register<AppShellOverlayHost, int?>(nameof(MaxVisibleInteractiveToasts),
            validate: static limit => limit is null or >= 0);
    public static readonly StyledProperty<IToastStackPolicy> ToastStackPolicyProperty =
        AvaloniaProperty.Register<AppShellOverlayHost, IToastStackPolicy>(nameof(ToastStackPolicy),
            ToastStackPolicies.InteractiveFirst, validate: static policy => policy is not null);
    public static readonly StyledProperty<ToastCorner> ToastCornerProperty =
        AvaloniaProperty.Register<AppShellOverlayHost, ToastCorner>(nameof(ToastCorner));
    public static readonly StyledProperty<Point?> ToastStackPositionProperty =
        AvaloniaProperty.Register<AppShellOverlayHost, Point?>(nameof(ToastStackPosition),
            validate: static position => position is not { } point || double.IsFinite(point.X) && double.IsFinite(point.Y));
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
    public static readonly AttachedProperty<string?> PopupAnchorProperty =
        AvaloniaProperty.RegisterAttached<AppShellOverlayHost, Control, string?>("PopupAnchor");
    public static readonly DirectProperty<AppShellOverlayHost, OverlayPresentation?> DialogProperty =
        AvaloniaProperty.RegisterDirect<AppShellOverlayHost, OverlayPresentation?>(nameof(Dialog), host => host.Dialog);
    public static readonly DirectProperty<AppShellOverlayHost, OverlayPresentation?> BottomSheetProperty =
        AvaloniaProperty.RegisterDirect<AppShellOverlayHost, OverlayPresentation?>(nameof(BottomSheet), host => host.BottomSheet);
    public static readonly DirectProperty<AppShellOverlayHost, bool> HasModalProperty =
        AvaloniaProperty.RegisterDirect<AppShellOverlayHost, bool>(nameof(HasModal), host => host.HasModal);
    public static readonly DirectProperty<AppShellOverlayHost, bool> IsContentBlockedProperty =
        AvaloniaProperty.RegisterDirect<AppShellOverlayHost, bool>(nameof(IsContentBlocked), host => host.IsContentBlocked);
    public static readonly DirectProperty<AppShellOverlayHost, bool> HasDialogProperty =
        AvaloniaProperty.RegisterDirect<AppShellOverlayHost, bool>(nameof(HasDialog), host => host.HasDialog);
    public static readonly DirectProperty<AppShellOverlayHost, ReadOnlyObservableCollection<OverlayPresentation>> ToastsProperty =
        AvaloniaProperty.RegisterDirect<AppShellOverlayHost, ReadOnlyObservableCollection<OverlayPresentation>>(
            nameof(Toasts), host => host.Toasts);

    public static readonly DirectProperty<AppShellOverlayHost, ReadOnlyObservableCollection<OverlayPresentation>> CornerToastsProperty =
        AvaloniaProperty.RegisterDirect<AppShellOverlayHost, ReadOnlyObservableCollection<OverlayPresentation>>(
            nameof(CornerToasts), host => host.CornerToasts);
    public static readonly DirectProperty<AppShellOverlayHost, ReadOnlyObservableCollection<OverlayPresentation>> PositionedToastsProperty =
        AvaloniaProperty.RegisterDirect<AppShellOverlayHost, ReadOnlyObservableCollection<OverlayPresentation>>(
            nameof(PositionedToasts), host => host.PositionedToasts);

    private readonly ObservableCollection<OverlayPresentation> _toasts = [];
    private readonly ObservableCollection<OverlayPresentation> _cornerToasts = [];
    private readonly ObservableCollection<OverlayPresentation> _positionedToasts = [];
    private readonly LinkedList<OverlayPresentation> _pendingToasts = new();
    private readonly Dictionary<ToastKey, OverlayPresentation> _keyedToasts = [];
    private readonly List<OverlayPresentation> _modals = [];
    private OverlayServices? _services;
    private OverlayPresentation? _modal;
    private bool _closingModals;
    private DrawerPage? _bottomSheetDrawer;
    private Panel? _closingDrawerPane;
    private bool _updatingDrawer;
    private OverlayPresentation? _popup;
    private Flyout? _flyout;
    private Flyout? _openingFlyout;
    private Control? _anchor;
    private Visual[] _anchorTree = [];
    private PopupAnchorId _anchorId;
    private IInputElement? _previousFocus;
    private TopLevel? _backHost;
    private IInsetsManager? _insets;
    private Thickness _safeAreaPadding;
    private ITransform? _toastStackTransform;
    private bool _notifyingToastCollection;
    private bool _updatingVisibleToasts;
    private IToastStackPolicy _lastValidToastStackPolicy = ToastStackPolicies.InteractiveFirst;
    private bool _toastUpdateInvalidated;
    private long _nextToastArrivalOrder;

    static AppShellOverlayHost()
    {
        PresentationContentProperty.Changed.AddClassHandler<Decorator>(OnPresentationContentChanged);
        SwipeGestureEvent.AddClassHandler<DrawerPage>(OnModalSwipe);
        ScrollGestureEvent.AddClassHandler<ScrollContentPresenter>(OnSheetScroll);
        ToastSwipeDirectionProperty.Changed.AddClassHandler<ContentPresenter>(UpdateToastSwipe);
    }

    public AppShellOverlayHost()
    {
        Toasts = new ReadOnlyObservableCollection<OverlayPresentation>(_toasts);
        CornerToasts = new ReadOnlyObservableCollection<OverlayPresentation>(_cornerToasts);
        PositionedToasts = new ReadOnlyObservableCollection<OverlayPresentation>(_positionedToasts);
        AddHandler(Thumb.DragStartedEvent, OnSheetDragStarted);
        AddHandler(Thumb.DragDeltaEvent, OnSheetDragDelta);
        AddHandler(Thumb.DragCompletedEvent, OnSheetDragCompleted);
        AddHandler(KeyDownEvent, OnSheetResizeKeyDown);
        AddHandler(KeyDownEvent, OnDrawerKeyDown, RoutingStrategies.Tunnel);
        AddHandler(PointerPressedEvent, OnModalPointerPressed, RoutingStrategies.Tunnel);
        AddHandler(PointerReleasedEvent, OnModalPointerReleased, RoutingStrategies.Tunnel);
        AddHandler(TappedEvent, OnModalTapped, RoutingStrategies.Bubble);
    }

    public AppShellSession? Session
    {
        get => GetValue(SessionProperty);
        set => SetValue(SessionProperty, value);
    }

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

    /// <summary>Limits visible toasts across the entire host. Null allows all toasts to be visible.</summary>
    public int? MaxVisibleToasts
    {
        get => GetValue(MaxVisibleToastsProperty);
        set => SetValue(MaxVisibleToastsProperty, value);
    }

    /// <summary>Limits interactive toasts within the total visible limit. Null applies only the total limit.</summary>
    public int? MaxVisibleInteractiveToasts
    {
        get => GetValue(MaxVisibleInteractiveToastsProperty);
        set => SetValue(MaxVisibleInteractiveToastsProperty, value);
    }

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
    public OverlayPresentation? Dialog => _modalSurface == ModalSurface.Dialog ? _modal : null;
    public OverlayPresentation? BottomSheet => _modalSurface == ModalSurface.BottomSheet ? _modal : null;
    public bool HasDialog => Dialog is not null;
    public bool HasModal => _modal is not null;

    /// <summary>Whether the current presentation blocks input to the host content.</summary>
    public bool IsContentBlocked => _modalSurface is ModalSurface.Dialog or ModalSurface.BottomSheet;
    internal bool HasDismissibleOverlay => TopDismissibleOverlay is not null;
    public ReadOnlyObservableCollection<OverlayPresentation> Toasts { get; }
    public ReadOnlyObservableCollection<OverlayPresentation> CornerToasts { get; }
    public ReadOnlyObservableCollection<OverlayPresentation> PositionedToasts { get; }

    private OverlayPresentation? TopDismissibleOverlay =>
        _popup ?? _modal ?? _toasts.LastOrDefault(static toast => toast.IsBackDismissible);

    /// <summary>Gets the presentation mounted in a decorator that can move with an adaptive dialog.</summary>
    public static OverlayPresentation? GetPresentationContent(Decorator owner) => owner.GetValue(PresentationContentProperty);

    public static void SetPresentationContent(Decorator owner, OverlayPresentation? presentation) =>
        owner.SetValue(PresentationContentProperty, presentation);

    private static void OnPresentationContentChanged(Decorator owner, AvaloniaPropertyChangedEventArgs args)
    {
        if (args.OldValue is OverlayPresentation previous)
        {
            owner.AttachedToVisualTree -= OnContentOwnerAttached;
            owner.DetachedFromVisualTree -= OnContentOwnerDetached;
            previous.ReleaseContent(owner);
        }

        if (args.NewValue is OverlayPresentation current)
        {
            owner.AttachedToVisualTree += OnContentOwnerAttached;
            owner.DetachedFromVisualTree += OnContentOwnerDetached;
            if (owner.IsAttachedToVisualTree())
            {
                current.PresentContent(owner);
            }
        }
    }

    private static void OnContentOwnerAttached(object? sender, VisualTreeAttachmentEventArgs args)
    {
        if (sender is Decorator owner)
        {
            GetPresentationContent(owner)?.PresentContent(owner);
        }
    }

    private static void OnContentOwnerDetached(object? sender, VisualTreeAttachmentEventArgs args)
    {
        if (sender is Decorator owner)
        {
            GetPresentationContent(owner)?.ReleaseContent(owner);
        }
    }

    public static string? GetPopupAnchor(Control control) => control.GetValue(PopupAnchorProperty);
    public static void SetPopupAnchor(Control control, string? id) => control.SetValue(PopupAnchorProperty, id);

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        DisconnectDrawer();
        base.OnApplyTemplate(e);
        var parentPresenter = e.NameScope.Find<ContentPresenter>(ParentDialogPresenterPart);
        _hasParentDialogPresenter = parentPresenter is not null;
        if (parentPresenter is not null)
        {
            parentPresenter.SetValue(IsEnabledProperty, false);
            parentPresenter.SetValue(IsHitTestVisibleProperty, false);
        }

        UpdateParentDialog(_modal);
        _bottomSheetDrawer = e.NameScope.Find<DrawerPage>(BottomSheetDrawerPart);
        if (_bottomSheetDrawer is { } drawer)
        {
            drawer.Closing += OnDrawerClosing;
            drawer.PropertyChanged += OnDrawerPropertyChanged;
            drawer.DetachedFromVisualTree += OnDrawerDetached;
            UpdateDismissalControls();
            UpdateDrawer();
        }
        if (_modal is { } modal && IsAdaptive(modal))
        {
            UpdateAdaptiveModal(modal);
        }
        else if (_bottomSheetDrawer is null && BottomSheet is { } sheet)
        {
            sheet.Dismiss(OverlayDismissal.HostClosed);
        }
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        Connect(Session?.Overlays);
        _backHost = TopLevel.GetTopLevel(this);
        if (_backHost is { } topLevel)
        {
            topLevel.BackRequested += OnBackRequested;
        }

        _insets = _backHost?.InsetsManager;
        if (_insets is { } insets)
        {
            insets.SafeAreaChanged += OnSafeAreaChanged;
        }

        UpdateSafeArea();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        if (_insets is { } insets)
        {
            insets.SafeAreaChanged -= OnSafeAreaChanged;
            _insets = null;
        }

        UpdateSafeArea();
        if (_backHost is { } topLevel)
        {
            topLevel.BackRequested -= OnBackRequested;
            _backHost = null;
        }

        Connect(null);
        ClearDrawerContent();
        base.OnDetachedFromVisualTree(e);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == SessionProperty && this.IsAttachedToVisualTree())
        {
            Connect(Session?.Overlays);
        }
        else if (change.Property == ApplySafeAreaPaddingProperty)
        {
            UpdateSafeArea();
        }
        else if (change.Property == BottomSheetSizingProperty || change.Property == MaxBottomSheetHeightProperty)
        {
            RefreshSheetMeasure();
        }
        else if (change.Property == ToastStackPolicyProperty)
        {
            ChangeToastPolicy();
        }
        else if (change.Property == MaxVisibleToastsProperty || change.Property == MaxVisibleInteractiveToastsProperty)
        {
            UpdateVisibleToasts();
        }
        else if (change.Property == ToastStackPositionProperty)
        {
            var position = ToastStackPosition;
            SetAndRaise(ToastStackTransformProperty, ref _toastStackTransform,
                position is { } point ? new TranslateTransform(point.X, point.Y) : null);
            PseudoClasses.Set(":positioned-toast-stack", ToastStackPosition.HasValue);
        }
        else if (change.Property == BoundsProperty && _modal is { } modal && IsAdaptive(modal))
        {
            UpdateAdaptiveModal(modal);
        }
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (_dismissTarget is not null)
        {
            OnModalKeyDown(this, e);
        }
        else if (!e.Handled && e.Key == Key.Escape && e.KeyModifiers == KeyModifiers.None && TryDismissTop())
        {
            e.Handled = true;
        }

        base.OnKeyDown(e);
    }

    internal void ShowDialog(OverlayPresentation presentation) => ShowModal(presentation);

    internal bool IsActiveModal(OverlayPresentation presentation) =>
        ReferenceEquals(_popup ?? _modal, presentation) && !presentation.IsClosed;

    internal void ShowBottomSheet(OverlayPresentation presentation)
    {
        PrepareBottomSheet(presentation);
        ShowModal(presentation);
    }

    private void PrepareBottomSheet(OverlayPresentation presentation)
    {
        ApplyTemplate();
        if (_bottomSheetDrawer is not { } drawer || !drawer.IsAttachedToVisualTree())
        {
            throw new InvalidOperationException(MissingBottomSheetDrawer);
        }

        presentation.IsBottomSheet = true;
    }

    private void ShowModal(OverlayPresentation presentation)
    {
        DismissStandalonePopup();
        _modals.Add(presentation);
        if (_modal is null)
        {
            _previousFocus = TopLevel.GetTopLevel(this)?.FocusManager?.GetFocusedElement();
            SetModal(presentation);
        }
    }

    private int VisibleToastLimit => MaxVisibleToasts ?? int.MaxValue;

    private bool HasInteractiveToastSlot => MaxVisibleInteractiveToasts is not { } limit ||
        _toasts.Count(static toast => toast.IsBackDismissible) < limit;

    internal void ShowToast(OverlayPresentation presentation, bool isInteractive = false)
    {
        presentation.IsBackDismissible = isInteractive;
        presentation.ToastArrivalOrder = _nextToastArrivalOrder++;
        if (!TryClassifyToast(presentation, out var plan))
        {
            return;
        }

        if (plan is not null)
        {
            plan.Add(presentation);
            plan.Schedule();
        }
        else
        {
            QueueOrShowToast(presentation);
        }
    }

    private void QueueOrShowToast(OverlayPresentation presentation)
    {
        if (_toastPlanScheduler is { } plan &&
            !ReferenceEquals(plan.Policy, ToastStackPolicy as ToastStackPlanPolicy))
        {
            _pendingToasts.AddLast(presentation);
            ChangeToastPolicy(throwOnInvalidOrder: false);
            return;
        }

        var canUpdateImmediately = !_notifyingToastCollection && !_updatingVisibleToasts;
        var visibleLimit = VisibleToastLimit;
        if (canUpdateImmediately && _pendingToasts.Count == 0 && _toasts.Count < visibleLimit &&
            (!presentation.IsBackDismissible || HasInteractiveToastSlot))
        {
            AddVisibleToast(presentation);
            return;
        }

        _pendingToasts.AddLast(presentation);
        if (!canUpdateImmediately || _toastUpdateInvalidated || _toasts.Count != visibleLimit ||
            RequiresReconciliationWhenFull(presentation))
        {
            UpdateVisibleToasts();
        }
    }

    private bool RequiresReconciliationWhenFull(OverlayPresentation incoming)
    {
        var policy = LegacyToastStackPolicy;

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
        if (!TryClassifyToast(presentation, out var matchingPlan))
        {
            return;
        }

        var plan = _toastPlanScheduler;
        _keyedToasts[key] = presentation;
        if (plan is not null && (matchingPlan is not null || plan.Contains(previous)))
        {
            var services = _services;
            var policy = plan.Policy;
            plan.Remove(previous);
            previous.Dismiss(OverlayDismissal.Replaced);
            if (!CanAdmitToast(presentation, services))
            {
                return;
            }

            if (!ReferenceEquals(plan.Policy, ToastStackPolicy as ToastStackPlanPolicy))
            {
                _pendingToasts.AddLast(presentation);
                ChangeToastPolicy(throwOnInvalidOrder: false);
                return;
            }

            if (!ReferenceEquals(policy, plan.Policy) && !TryClassifyToast(presentation, out matchingPlan))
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

        if (_pendingToasts.Find(previous) is { } pending)
        {
            pending.Value = presentation;
            previous.Dismiss(OverlayDismissal.Replaced);
            UpdateVisibleToasts();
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
                    var viewIndex = _toasts.Take(index).Count(toast => ReferenceEquals(ToastViewFor(toast), currentView));
                    currentView.Insert(viewIndex, presentation);
                }
            });
        }
        finally
        {
            previous.Dismiss(OverlayDismissal.Replaced);
        }

        ToastBecameVisible(presentation);
        UpdateVisibleToasts();
    }

    private void AddVisibleToast(OverlayPresentation presentation, TimeSpan? policyDefaultDuration = null)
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
            _services?.NotifyChanged();
        }

        AnnounceToast(presentation);
    }

    private void HideVisibleToast(OverlayPresentation presentation)
    {
        presentation.ToastLifetime?.Pause();
        ChangeToasts(() =>
        {
            _toasts.Remove(presentation);
            ToastViewFor(presentation).Remove(presentation);
        });

        if (presentation.IsBackDismissible)
        {
            _services?.NotifyChanged();
        }
    }

    private void UpdateVisibleToasts(bool throwOnInvalidOrder = false)
    {
        if (_notifyingToastCollection || _updatingVisibleToasts)
        {
            _toastUpdateInvalidated = true;
            Dispatcher.UIThread.Post(() => UpdateVisibleToasts());
            return;
        }

        _updatingVisibleToasts = true;
        _toastUpdateInvalidated = false;
        try
        {
            ReconcileVisibleToasts();
            if (!_toastUpdateInvalidated)
            {
                ReconcilePlannedToasts();
            }
        }
        catch (InvalidToastOrderException) when (!throwOnInvalidOrder)
        {
            Logger.TryGet(LogEventLevel.Error, LogArea.Control)?.Log(this, InvalidToastOrder);
        }
        finally
        {
            _updatingVisibleToasts = false;
        }
    }

    private void ReconcileVisibleToasts()
    {
        var excessInteractive = MaxVisibleInteractiveToasts is { } limit
            ? _toasts.Count(static toast => toast.IsBackDismissible) - limit
            : 0;
        if (excessInteractive <= 0 && _toasts.Count <= VisibleToastLimit &&
            (_pendingToasts.Count == 0 || VisibleToastLimit == 0))
        {
            return;
        }

        var policy = LegacyToastStackPolicy;
        OrderedToast[]? ordered;
        try
        {
            ordered = OrderToastStack(policy);
        }
        catch (InvalidToastOrderException)
        {
            SetCurrentValue(ToastStackPolicyProperty, _lastValidToastStackPolicy);
            throw;
        }

        if (ordered is null)
        {
            return;
        }

        _lastValidToastStackPolicy = ToastStackPolicy;
        TrimVisibleToasts(ordered, excessInteractive, interactiveOnly: true);
        TrimVisibleToasts(ordered, _toasts.Count - VisibleToastLimit, interactiveOnly: false);

        while (!_toastUpdateInvalidated && _pendingToasts.Count > 0 && VisibleToastLimit > 0)
        {
            var next = FindNextPendingToast(ordered, policy, out var displaced);
            if (next < 0 || _toastUpdateInvalidated)
            {
                return;
            }

            if (displaced >= 0)
            {
                RequeueVisibleToast(ordered, displaced);
            }

            var pending = ordered[next].PendingNode!;
            if (_toastUpdateInvalidated || pending.List != _pendingToasts)
            {
                return;
            }

            _pendingToasts.Remove(pending);
            ordered[next].PendingNode = null;
            ordered[next].IsVisible = true;
            AddVisibleToast(pending.Value);
        }
    }

    private sealed class InvalidToastOrderException : InvalidOperationException
    {
        public InvalidToastOrderException() : base(InvalidToastOrder)
        {
        }
    }

    private OrderedToast[]? OrderToastStack(IToastStackPolicy policy)
    {
        var count = _toasts.Count + _pendingToasts.Count;
        var byArrival = new Dictionary<long, OrderedToast>(count);
        var items = new ToastStackItem[count];
        var index = 0;
        foreach (var toast in _toasts)
        {
            Capture(toast, null);
        }

        for (var pending = _pendingToasts.First; pending is not null; pending = pending.Next)
        {
            Capture(pending.Value, pending);
        }

        var policyOrder = policy.Order(Array.AsReadOnly(items));
        if (_toastUpdateInvalidated)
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
            if (_toastUpdateInvalidated)
            {
                return null;
            }

            if (!byArrival.Remove(item.ArrivalOrder, out var original))
            {
                throw new InvalidToastOrderException();
            }

            ordered[index++] = original;
        }

        if (_toastUpdateInvalidated)
        {
            return null;
        }

        if (index != count)
        {
            throw new InvalidToastOrderException();
        }

        return ordered;

        void Capture(OverlayPresentation presentation, LinkedListNode<OverlayPresentation>? pending)
        {
            var item = ToastPlanScheduler.Describe(presentation);
            items[index++] = item;
            byArrival.Add(item.ArrivalOrder, new OrderedToast(presentation, item, pending, pending is null));
        }
    }

    private void TrimVisibleToasts(OrderedToast[] ordered, int excess, bool interactiveOnly)
    {
        for (var index = ordered.Length - 1; index >= 0 && excess > 0 && !_toastUpdateInvalidated; index--)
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
        if (_toastPlanScheduler?.Contains(presentation) != true)
        {
            ordered[index].PendingNode = _pendingToasts.AddLast(presentation);
        }

        HideVisibleToast(presentation);
    }

    private int FindNextPendingToast(OrderedToast[] ordered, IToastStackPolicy policy, out int displaced)
    {
        var hasSlot = _toasts.Count < VisibleToastLimit;
        var hasInteractiveSlot = HasInteractiveToastSlot;

        for (var index = 0; index < ordered.Length && !_toastUpdateInvalidated; index++)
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

    private int FindPreemptableToast(OrderedToast[] ordered, IToastStackPolicy policy, int incoming, bool interactiveOnly)
    {
        for (var index = ordered.Length - 1; index > incoming && !_toastUpdateInvalidated; index--)
        {
            var visible = ordered[index];
            if (visible.IsVisible && (!interactiveOnly || visible.Item.IsInteractive) &&
                policy.CanPreempt(ordered[incoming].Item, visible.Item))
            {
                return index;
            }
        }

        return -1;
    }

    private record struct OrderedToast(OverlayPresentation Presentation, ToastStackItem Item,
        LinkedListNode<OverlayPresentation>? PendingNode, bool IsVisible);

    private ObservableCollection<OverlayPresentation> ToastViewFor(OverlayPresentation presentation) =>
        presentation.HasToastPosition ? _positionedToasts : _cornerToasts;

    private void OnSafeAreaChanged(object? sender, SafeAreaChangedArgs e) => UpdateSafeArea();

    private void UpdateSafeArea() =>
        SetAndRaise(SafeAreaPaddingProperty, ref _safeAreaPadding,
            ApplySafeAreaPadding ? _insets?.SafeAreaPadding ?? default : default);

    private void AnnounceToast(OverlayPresentation presentation)
    {
        Dispatcher.UIThread.Post(() =>
        {
            if (presentation.Content is string message && _toasts.Contains(presentation) &&
                this.GetVisualDescendants().OfType<ItemsControl>()
                    .FirstOrDefault(control => (ReferenceEquals(control.ItemsSource, Toasts) ||
                        ReferenceEquals(control.ItemsSource, presentation.HasToastPosition ? PositionedToasts : CornerToasts)) &&
                        control.IsEffectivelyVisible &&
                        AutomationProperties.GetLiveSetting(control) != AutomationLiveSetting.Off) is { } presenter)
            {
                var previous = AutomationProperties.GetName(presenter);
                AutomationProperties.SetName(presenter, message);
                ControlAutomationPeer.CreatePeerForElement(presenter)?
                    .RaisePropertyChangedEvent(AutomationElementIdentifiers.NameProperty, previous, message);
            }
        }, DispatcherPriority.Loaded);
    }

    internal void ShowPopup(PopupAnchorId id, OverlayPresentation presentation)
    {
        if (FindPopupAnchor(id) is not { } anchor)
        {
            presentation.Dismiss(OverlayDismissal.AnchorUnavailable);
            return;
        }

        if (_popup is { } current && ReferenceEquals(current, _modal))
        {
            presentation.Dismiss(OverlayDismissal.Replaced);
            return;
        }

        DismissStandalonePopup();
        if (!OpenPopup(id, anchor, presentation))
        {
            presentation.Dismiss(OverlayDismissal.AnchorUnavailable);
        }
    }

    private bool OpenPopup(PopupAnchorId id, Control anchor, OverlayPresentation presentation)
    {
        var flyout = new Flyout();
        flyout.Content = CreatePopupContent(presentation);

        if (presentation.IsClosed || _popup is not null ||
            (presentation.AnchoredPresentation is not null && !CanOpenAdaptivePopup(presentation)) ||
            !anchor.IsAttachedToVisualTree() || !anchor.IsEffectivelyEnabled || !anchor.IsEffectivelyVisible ||
            !string.Equals(GetPopupAnchor(anchor), id.Value, StringComparison.Ordinal))
        {
            return false;
        }

        _popup = presentation;
        _anchor = anchor;
        _anchorId = id;
        _anchorTree = [_anchor, .. _anchor.GetVisualAncestors()];
        foreach (var visual in _anchorTree)
        {
            visual.PropertyChanged += OnAnchorPropertyChanged;
        }

        _anchor.DetachedFromVisualTree += OnAnchorDetached;
        _flyout = flyout;
        flyout.Closing += OnPopupClosing;
        flyout.Closed += OnPopupClosed;
        ObserveDismissal(presentation, ModalSurface.AnchoredPopup);
        var previousOpening = _openingFlyout;
        _openingFlyout = flyout;
        try
        {
            flyout.ShowAt(anchor);
            if (!ReferenceEquals(_flyout, flyout))
            {
                return false;
            }

            if (!flyout.IsOpen)
            {
                ClosePopup();
                return false;
            }

            _services?.NotifyChanged();
            return true;
        }
        catch
        {
            if (ReferenceEquals(_flyout, flyout))
            {
                ClosePopup();
            }

            throw;
        }
        finally
        {
            _openingFlyout = previousOpening;
            if (!ReferenceEquals(_flyout, flyout))
            {
                HidePopup(flyout);
            }
        }
    }

    internal void RemovePresentation(OverlayPresentation presentation)
    {
        var wasPopup = ReferenceEquals(_popup, presentation);
        if (wasPopup)
        {
            ClosePopup();
        }

        var modalIndex = _modals.IndexOf(presentation);
        if (modalIndex >= 0)
        {
            _modals.RemoveAt(modalIndex);
            if (ReferenceEquals(_modal, presentation))
            {
                var next = _closingModals ? null : _modals.FirstOrDefault();
                var restoreFocus = ReferenceEquals(next, presentation.ModalParent)
                    ? presentation.ModalParentFocus
                    : null;
                SetModal(next, restoreFocus);
                if (_modal is null && _previousFocus is { } focus)
                {
                    _previousFocus = null;
                    if (focus is Control { IsEffectivelyEnabled: true, IsEffectivelyVisible: true } control &&
                        ReferenceEquals(TopLevel.GetTopLevel(control), TopLevel.GetTopLevel(this)))
                    {
                        focus.Focus();
                    }
                }
            }
            else
            {
                CloseChildWhenOwnerCloses(modalIndex, presentation);
            }

            presentation.ModalParent = null;
            presentation.ModalParentFocus = null;
        }
        else if (!wasPopup)
        {
            RemoveToast(presentation);
        }
    }

    private void RemoveToast(OverlayPresentation presentation)
    {
        if (_notifyingToastCollection || _updatingVisibleToasts)
        {
            _toastUpdateInvalidated = true;
            if (presentation.IsBackDismissible && _toasts.Contains(presentation))
            {
                presentation.IsBackDismissible = false;
                _services?.NotifyChanged();
            }

            Dispatcher.UIThread.Post(() =>
            {
                RemoveToast(presentation);
                UpdateVisibleToasts();
            });
            return;
        }

        if (presentation.ToastKey is { } key &&
            _keyedToasts.TryGetValue(key, out var current) && ReferenceEquals(current, presentation))
        {
            _keyedToasts.Remove(key);
        }

        var plan = _toastPlanScheduler;
        var removedFromPlan = plan?.Remove(presentation) == true;
        _pendingToasts.Remove(presentation);
        if (_toasts.Contains(presentation))
        {
            HideVisibleToast(presentation);
            UpdateVisibleToasts();
        }

        if (removedFromPlan)
        {
            plan!.Schedule();
        }
    }

    private void ChangeToasts(Action change)
    {
        _notifyingToastCollection = true;
        try
        {
            change();
        }
        finally
        {
            _notifyingToastCollection = false;
        }
    }

    internal bool TryDismissTop()
    {
        var active = TopDismissibleOverlay;
        if (active is not null && (ReferenceEquals(active, _popup) || ReferenceEquals(active, _modal)))
        {
            RequestUserDismissal(active, ModalDismissal.Back, ModalDismissTrigger.Back);
        }
        else
        {
            active?.RequestDismiss(OverlayDismissal.Dismissed);
        }
        return active is not null;
    }

    internal void ClosePresentations()
    {
        _previousFocus = null;
        _closingModals = true;
        try
        {
            _popup?.Dismiss(OverlayDismissal.HostClosed);
            foreach (var modal in _modals.ToArray())
            {
                modal.Dismiss(OverlayDismissal.HostClosed);
            }
        }
        finally
        {
            _closingModals = false;
        }

        // A terminal close must release the drawer content even when the render clock has stopped.
        ClearDrawerContent();

        var pendingToasts = _pendingToasts.ToArray();
        _pendingToasts.Clear();
        if (_toastPlanScheduler is { } plan)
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

    private void Connect(OverlayServices? services)
    {
        var previous = _services;
        if (ReferenceEquals(previous, services))
        {
            return;
        }

        services?.Attach(this);
        _services = services;
        previous?.Detach(this);
    }

    private void UpdateAdaptiveModal(OverlayPresentation modal)
    {
        if (ResolveSurface(modal) != _modalSurface)
        {
            SetModal(modal);
        }
    }

    private void SetModal(OverlayPresentation? modal, Control? focusedEditor = null)
    {
        var previousDialog = Dialog;
        var previousSheet = BottomSheet;
        var hadModal = HasModal;
        var wasContentBlocked = IsContentBlocked;
        focusedEditor ??= modal is not null && ReferenceEquals(_modal, modal)
            ? TopLevel.GetTopLevel(this)?.FocusManager?.GetFocusedElement() as Control
            : null;
        var surface = ResolveSurface(modal);
        if (_popup is { } previousPopup && ReferenceEquals(previousPopup, _modal) &&
            (!ReferenceEquals(previousPopup, modal) || surface != ModalSurface.AnchoredPopup))
        {
            ClosePopup();
        }

        _modal = modal;
        _modalSurface = surface;
        ObserveDismissal(modal, surface);

        UpdateParentDialog(modal);
        if (!ReferenceEquals(previousDialog, Dialog))
        {
            RaisePropertyChanged(DialogProperty, previousDialog, Dialog);
            var hadDialog = previousDialog is not null;
            if (hadDialog != HasDialog)
            {
                RaisePropertyChanged(HasDialogProperty, hadDialog, HasDialog);
            }
        }

        if (!ReferenceEquals(previousSheet, BottomSheet))
        {
            RaisePropertyChanged(BottomSheetProperty, previousSheet, BottomSheet);
            UpdateDrawer();
        }

        if (wasContentBlocked != IsContentBlocked)
        {
            RaisePropertyChanged(IsContentBlockedProperty, wasContentBlocked, IsContentBlocked);
        }

        if (hadModal != HasModal)
        {
            RaisePropertyChanged(HasModalProperty, hadModal, HasModal);
            _services?.NotifyChanged();
        }

        if (modal is not null && surface == ModalSurface.AnchoredPopup)
        {
            // A native flyout can force layout. Open it after the host and anchor have finished arranging.
            Dispatcher.UIThread.Post(() => ShowAdaptivePopup(modal, focusedEditor), DispatcherPriority.Loaded);
        }
        else if (modal is not null)
        {
            Dispatcher.UIThread.Post(() => FocusModal(modal, focusedEditor), DispatcherPriority.Loaded);
        }
    }

    private void FocusModal(OverlayPresentation modal, Control? focusedEditor)
    {
        if (!ReferenceEquals(_modal, modal))
        {
            return;
        }

        if (_modalSurface == ModalSurface.BottomSheet &&
            (_bottomSheetDrawer is not { } drawer || !drawer.IsAttachedToVisualTree()))
        {
            modal.Dismiss(OverlayDismissal.HostClosed);
            return;
        }

        var visible = this.GetVisualDescendants().OfType<Control>()
            .Where(control => control.IsEffectivelyVisible && control.IsEffectivelyEnabled);
        var presenter = visible.OfType<ContentPresenter>()
            .FirstOrDefault(control => ReferenceEquals(control.Content, modal)) ??
            visible.FirstOrDefault(control => control.Name == "DialogPresenter");
        if (presenter is not null && focusedEditor is { IsEffectivelyEnabled: true, IsEffectivelyVisible: true } &&
            focusedEditor.GetVisualAncestors().Contains(presenter) && focusedEditor.Focus())
        {
            return;
        }

        var target = presenter?.GetVisualDescendants().OfType<Control>()
            .FirstOrDefault(control => control.Focusable && control.IsEffectivelyEnabled && control.IsEffectivelyVisible &&
                (control is not Thumb thumb || !GetIsBottomSheetResizeHandle(thumb)));
        if ((target ?? presenter)?.Focus() != true && _modalSurface == ModalSurface.BottomSheet)
        {
            _bottomSheetDrawer?.Focus();
        }
    }

    private void UpdateDrawer()
    {
        if (_updatingDrawer || _bottomSheetDrawer is not { } drawer)
        {
            return;
        }

        StopObservingDrawerPane();
        var sheet = BottomSheet;
        _updatingDrawer = true;
        try
        {
            drawer.SetCurrentValue(IsHitTestVisibleProperty, sheet is not null);
            if (sheet is not null)
            {
                drawer.SetCurrentValue(DrawerPage.DrawerProperty, sheet);
                drawer.SetCurrentValue(IsVisibleProperty, true);
                ApplySheetDetent(drawer, sheet);
            }

            drawer.SetCurrentValue(DrawerPage.IsOpenProperty, sheet is not null);
        }
        finally
        {
            _updatingDrawer = false;
        }

        if (sheet is null)
        {
            // The native theme animates the pane height after IsOpen becomes false.
            // Keep the content until it collapses. Custom themes without this part close immediately.
            var pane = !HasDialog && drawer.Drawer is not null
                ? drawer.GetVisualDescendants().OfType<Panel>().FirstOrDefault(control =>
                    control.Name == NativeDrawerPanePart && control.TemplatedParent is SplitView)
                : null;
            if (pane is { Bounds.Height: > 0 })
            {
                _closingDrawerPane = pane;
                pane.PropertyChanged += OnClosingDrawerPaneChanged;
            }
            else
            {
                ClearDrawerContent();
            }
        }
    }

    private void OnDrawerClosing(object? sender, DrawerClosingEventArgs args)
    {
        if (_updatingDrawer || args.Cancel || !ReferenceEquals(args.Source, _bottomSheetDrawer) ||
            BottomSheet is not { } sheet)
        {
            return;
        }

        // A native close has no source. Only allow it when no input path needs to be distinguished.
        const ModalDismissal NativeInputs = ModalDismissal.Back | ModalDismissal.Escape |
            ModalDismissal.Swipe | ModalDismissal.Backdrop;
        var allowNative = EffectiveDismissal.HasFlag(NativeInputs);
        if (!allowNative || sheet.DismissalGuard is not null)
        {
            args.Cancel = true;
            Dispatcher.UIThread.Post(UpdateDrawer);
            if (allowNative)
            {
                sheet.RequestDismiss(OverlayDismissal.Dismissed, ModalDismissTrigger.Native);
            }
        }
    }

    private void OnDrawerPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs args)
    {
        if (args.Property == BoundsProperty && sender is DrawerPage resized &&
            ReferenceEquals(resized, _bottomSheetDrawer) && BottomSheet is { } active)
        {
            if (active.Detents is not null)
            {
                ApplySheetDetent(resized, active);
            }
            else
            {
                RefreshSheetMeasure();
            }
        }
        if (_updatingDrawer || args.Property != DrawerPage.IsOpenProperty || args.NewValue is not false ||
            !ReferenceEquals(sender, _bottomSheetDrawer) || BottomSheet is not { } sheet)
        {
            return;
        }

        _updatingDrawer = true;
        try
        {
            sheet.Dismiss(OverlayDismissal.Dismissed);
        }
        finally
        {
            _updatingDrawer = false;
            // Reopen a queued sheet only after the native close notification returns.
            Dispatcher.UIThread.Post(UpdateDrawer);
        }
    }

    private void OnDrawerDetached(object? sender, VisualTreeAttachmentEventArgs args)
    {
        // A valid replacement template will connect its new drawer during the same layout pass.
        Dispatcher.UIThread.Post(() =>
        {
            if (sender is DrawerPage drawer && ReferenceEquals(drawer, _bottomSheetDrawer) &&
                this.IsAttachedToVisualTree() && !drawer.IsAttachedToVisualTree())
            {
                DisconnectDrawer();
                BottomSheet?.Dismiss(OverlayDismissal.HostClosed);
            }
        });
    }

    private void OnClosingDrawerPaneChanged(object? sender, AvaloniaPropertyChangedEventArgs args)
    {
        if (args.Property == BoundsProperty && _closingDrawerPane is { Bounds.Height: <= 0 })
        {
            ClearDrawerContent();
        }
    }

    private void ClearDrawerContent()
    {
        StopObservingDrawerPane();
        ClearSheetDetent();
        if (_bottomSheetDrawer is { } drawer)
        {
            drawer.SetCurrentValue(IsVisibleProperty, false);
            drawer.SetCurrentValue(DrawerPage.DrawerProperty, null);
        }
    }

    private void StopObservingDrawerPane()
    {
        if (_closingDrawerPane is { } pane)
        {
            pane.PropertyChanged -= OnClosingDrawerPaneChanged;
            _closingDrawerPane = null;
        }
    }

    private void DisconnectDrawer()
    {
        StopObservingDrawerPane();
        ClearSheetDetent();
        if (_bottomSheetDrawer is { } drawer)
        {
            drawer.Closing -= OnDrawerClosing;
            drawer.PropertyChanged -= OnDrawerPropertyChanged;
            drawer.DetachedFromVisualTree -= OnDrawerDetached;
            _bottomSheetDrawer = null;
        }
    }

    private void OnAnchorDetached(object? sender, VisualTreeAttachmentEventArgs e)
    {
        if (ReferenceEquals(sender, _anchor))
        {
            HandlePopupAnchorLoss();
        }
    }

    private void OnBackRequested(object? sender, RoutedEventArgs e)
    {
        if (!e.Handled && TryDismissTop())
        {
            e.Handled = true;
        }
    }

    private void OnAnchorPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        var hidden = e.Property == Visual.IsVisibleProperty && e.NewValue is false &&
            sender is Visual visual && _anchorTree.Contains(visual);
        var disabled = ReferenceEquals(sender, _anchor) &&
            e.Property == IsEffectivelyEnabledProperty && e.NewValue is false;
        var renamed = e.Property == PopupAnchorProperty && sender is Control control &&
            ReferenceEquals(control, _anchor) && !string.Equals(GetPopupAnchor(control), _anchorId.Value, StringComparison.Ordinal);
        if (hidden || disabled || renamed)
        {
            HandlePopupAnchorLoss();
        }
    }

    private void OnPopupClosing(object? sender, CancelEventArgs args)
    {
        if (args.Cancel || !ReferenceEquals(sender, _flyout) || _popup is not { } popup)
        {
            return;
        }

        if (!EffectiveDismissal.HasFlag(ModalDismissal.Backdrop) || popup.DismissalGuard is not null)
        {
            args.Cancel = true;
            RequestUserDismissal(popup, ModalDismissal.Backdrop, ModalDismissTrigger.Backdrop);
        }
    }

    private void OnPopupClosed(object? sender, EventArgs e)
    {
        if (ReferenceEquals(sender, _flyout))
        {
            if (_anchor is not { IsEffectivelyEnabled: true, IsEffectivelyVisible: true } anchor ||
                !anchor.IsAttachedToVisualTree())
            {
                HandlePopupAnchorLoss();
            }
            else
            {
                _popup?.Dismiss(OverlayDismissal.Dismissed);
            }
        }
    }

    private void ClosePopup(bool notify = true)
    {
        _popup = null;
        ObserveDismissal(_modal, _modalSurface);
        foreach (var visual in _anchorTree)
        {
            visual.PropertyChanged -= OnAnchorPropertyChanged;
        }

        _anchorTree = [];
        if (_anchor is { } anchor)
        {
            anchor.DetachedFromVisualTree -= OnAnchorDetached;
            _anchor = null;
        }

        if (_flyout is { } flyout)
        {
            _flyout = null;
            flyout.Closing -= OnPopupClosing;
            flyout.Closed -= OnPopupClosed;
            // ShowAt can attach the form before it finishes subscribing to the anchor.
            if (!ReferenceEquals(flyout, _openingFlyout))
            {
                HidePopup(flyout);
            }
        }

        if (notify)
        {
            _services?.NotifyChanged();
        }
    }

    private static void HidePopup(Flyout flyout)
    {
        flyout.Hide();
        flyout.Content = null;
    }
}

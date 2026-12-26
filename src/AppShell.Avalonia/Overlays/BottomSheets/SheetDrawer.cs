namespace AppShell.Avalonia.Overlays.BottomSheets;

using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Data;
using global::Avalonia.Input;
using global::Avalonia.Layout;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Overlays.Dismissal;
using global::AppShell.Avalonia.Overlays.Hosting;
using global::AppShell.Avalonia.Overlays.Results;

internal sealed class SheetDrawer
{
    public static readonly AttachedProperty<bool> AnimateCloseProperty =
        AvaloniaProperty.RegisterAttached<Panel, bool>("AnimateClose", typeof(SheetDrawer));

    public static bool GetAnimateClose(Panel pane) => pane.GetValue(AnimateCloseProperty);
    public static void SetAnimateClose(Panel pane, bool value) => pane.SetValue(AnimateCloseProperty, value);

    private const string MissingBottomSheetDrawer =
        "Bottom sheets require a DrawerPage named PART_BottomSheetDrawer in the overlay host template.";

    internal DrawerPage? BottomSheetDrawer { get; private set; }
    private BottomSheetMeasure? _body;
    private BottomSheetMeasure? _header;
    private BottomSheetMeasure? _footer;
    private bool _heightPending;
    private bool _updatingTemplates;
    private EventHandler? _pendingOpen;
    private Panel? _closingDrawerPane;
    private IDisposable? _gestureOverride;
    private bool _updatingDrawer;

    private readonly AppShellOverlayHost _host;

    internal SheetDrawer(AppShellOverlayHost host)
    {
        _host = host;
    }

    internal void Connect(DrawerPage? drawer)
    {
        BottomSheetDrawer = drawer;
        if (drawer is null)
        {
            return;
        }

        // A native drawer recognizes a swipe on the whole surface before the pointer is released.
        _gestureOverride = drawer.SetValue(DrawerPage.IsGestureEnabledProperty, false, BindingPriority.Animation);
        drawer.Closing += OnDrawerClosing;
        drawer.PropertyChanged += OnDrawerPropertyChanged;
        drawer.DetachedFromVisualTree += OnDrawerDetached;
        _host.Input.UpdateDismissalControls();
        UpdateDrawer();
    }

    internal double HeightLimit => BottomSheetDrawer is { Bounds.Height: > 0 } drawer
        ? Math.Min(_host.MaxBottomSheetHeight, drawer.Bounds.Height)
        : _host.MaxBottomSheetHeight;

    internal double HeaderAndFooterHeight => (_header?.MeasuredHeight ?? 0) + (_footer?.MeasuredHeight ?? 0);

    private double GetSheetHeight(BottomSheetMeasure body) =>
        Math.Min(HeightLimit, body.MeasuredHeight + HeaderAndFooterHeight);

    internal void InvalidateBody() => _body?.InvalidateMeasure();

    internal void RefreshSheetMeasure()
    {
        if (_host.BottomSheet is not { Modal.Detents: null })
        {
            return;
        }

        var auto = _host.BottomSheetSizing == BottomSheetSizing.Content;
        if (!auto)
        {
            _host.Resize.ClearSheetDetent();
        }

        UpdateTemplates(auto);
    }

    private void UpdateTemplates(bool auto)
    {
        if (_updatingTemplates || BottomSheetDrawer is not { } drawer)
        {
            return;
        }

        _updatingTemplates = true;
        try
        {
            BottomSheetMeasure.Update(ref _header, this, DrawerPage.DrawerHeaderTemplateProperty,
                auto && drawer.DrawerHeader is not null);
            BottomSheetMeasure.Update(ref _footer, this, DrawerPage.DrawerFooterTemplateProperty,
                auto && drawer.DrawerFooter is not null);
            BottomSheetMeasure.Update(ref _body, this, DrawerPage.DrawerTemplateProperty, auto);
        }
        finally
        {
            _updatingTemplates = false;
        }
    }

    internal void ScheduleHeight()
    {
        if (_host.Resize.IsDragging || _heightPending || _pendingOpen is not null || _body is null ||
            BottomSheetDrawer is not { } drawer ||
            drawer.DrawerLength.Equals(GetSheetHeight(_body)))
        {
            return;
        }

        // Defer changes to the parent until all three slots have finished measuring.
        _heightPending = true;
        Dispatcher.UIThread.Post(ApplyHeight, DispatcherPriority.Loaded);
    }

    private void ApplyHeight()
    {
        _heightPending = false;
        if (!_host.Resize.IsDragging && BottomSheetDrawer is { Bounds.Height: > 0 } drawer &&
            _body is { IsMeasureValid: true } body &&
            _host.BottomSheet is { Modal.Detents: null } sheet && ReferenceEquals(body.Content, sheet))
        {
            _host.Resize.SetSheetLength(drawer, GetSheetHeight(body));
        }
    }

    internal void PrepareBottomSheet(OverlayPresentation presentation)
    {
        _host.ApplyTemplate();
        if (BottomSheetDrawer is not { } drawer || !drawer.IsAttachedToVisualTree())
        {
            throw new InvalidOperationException(MissingBottomSheetDrawer);
        }

        presentation.Modal.IsBottomSheet = true;
    }

    private void MeasureAfterLayout(DrawerPage drawer, OverlayPresentation sheet)
    {
        // Opening and replacing the sheet template both need one pass with the new visual tree.
        if (_pendingOpen is not null)
        {
            return;
        }

        _pendingOpen = OnLayoutUpdated;
        drawer.LayoutUpdated += _pendingOpen;

        bool IsCurrent() => !sheet.IsClosed && ReferenceEquals(drawer, BottomSheetDrawer) &&
                            ReferenceEquals(sheet, _host.BottomSheet) && ReferenceEquals(drawer.Drawer, sheet);

        void OnLayoutUpdated(object? sender, EventArgs args)
        {
            if (!IsCurrent() || !drawer.IsArrangeValid || drawer.Bounds.Height <= 0)
            {
                return;
            }

            StopObservingLayout();
            _host.Resize.MeasureDetentHandle(drawer, sheet);
            if (drawer.IsOpen)
            {
                return;
            }

            ApplyHeight();

            // Finish mounting the form before starting the native animation clock.
            Dispatcher.UIThread.Post(Open, DispatcherPriority.Render);
        }

        void Open()
        {
            if (IsCurrent())
            {
                drawer.SetCurrentValue(DrawerPage.IsOpenProperty, true);
            }
        }
    }

    internal void UpdateDrawer()
    {
        if (_updatingDrawer || BottomSheetDrawer is not { } drawer)
        {
            return;
        }

        StopObservingLayout();
        var sheet = _host.BottomSheet;
        _updatingDrawer = true;
        try
        {
            drawer.SetCurrentValue(InputElement.IsHitTestVisibleProperty, sheet is not null);
            if (sheet is not null)
            {
                UpdateTemplates(sheet.Modal.Detents is null && _host.BottomSheetSizing == BottomSheetSizing.Content);
                drawer.SetCurrentValue(DrawerPage.DrawerProperty, sheet);
                drawer.SetCurrentValue(Visual.IsVisibleProperty, true);
                _host.Resize.ApplySheetDetent(drawer, sheet);
            }
            else
            {
                drawer.SetCurrentValue(DrawerPage.IsOpenProperty, false);
            }
        }
        finally
        {
            _updatingDrawer = false;
        }

        // A form can complete synchronously while its content is being attached.
        if (!ReferenceEquals(drawer, BottomSheetDrawer) || !ReferenceEquals(sheet, _host.BottomSheet))
        {
            Dispatcher.UIThread.Post(UpdateDrawer);
            return;
        }

        if (sheet is null)
        {
            // Only our theme opts in. A custom pane can remain full-height while translating off screen.
            _closingDrawerPane = !_host.HasDialog && drawer.Drawer is not null
                ? drawer.GetVisualDescendants().OfType<Panel>().FirstOrDefault(pane =>
                    GetAnimateClose(pane) && pane.TemplatedParent is SplitView split && split.TemplatedParent == drawer)
                : null;
            FinishClose();
        }
        else if (!drawer.IsOpen)
        {
            MeasureAfterLayout(drawer, sheet);
        }
    }

    private void OnDrawerClosing(object? sender, DrawerClosingEventArgs args)
    {
        if (_updatingDrawer || args.Cancel || !ReferenceEquals(args.Source, BottomSheetDrawer) ||
            _host.BottomSheet is not { } sheet)
        {
            return;
        }

        // A native close has no source. Only allow it when no input path needs to be distinguished.
        const ModalDismissal NativeInputs = ModalDismissal.Back | ModalDismissal.Escape |
                                            ModalDismissal.Swipe | ModalDismissal.Backdrop;
        var allowNative = _host.Input.EffectiveDismissal.HasFlag(NativeInputs);
        if (!allowNative || sheet.Modal.Guard is not null)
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
        if (args.Property == DrawerPage.DrawerTemplateProperty && sender is DrawerPage { IsOpen: true } open &&
            _host.BottomSheet is { Modal.Detents: not null } current)
        {
            MeasureAfterLayout(open, current);
        }
        else if (args.Property == DrawerPage.DrawerTemplateProperty ||
            args.Property == DrawerPage.DrawerHeaderProperty || args.Property == DrawerPage.DrawerFooterProperty ||
            args.Property == DrawerPage.DrawerHeaderTemplateProperty ||
            args.Property == DrawerPage.DrawerFooterTemplateProperty)
        {
            RefreshSheetMeasure();
        }

        if (args.Property == Visual.BoundsProperty && sender is DrawerPage resized &&
            ReferenceEquals(resized, BottomSheetDrawer) && _host.BottomSheet is { } active)
        {
            if (active.Modal.Detents is not null)
            {
                _host.Resize.ApplySheetDetent(resized, active);
            }
            else
            {
                RefreshSheetMeasure();
            }
        }

        if (_updatingDrawer || args.Property != DrawerPage.IsOpenProperty || args.NewValue is not false ||
            !ReferenceEquals(sender, BottomSheetDrawer) || _host.BottomSheet is not { } sheet)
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
            if (sender is DrawerPage drawer && ReferenceEquals(drawer, BottomSheetDrawer) &&
                _host.IsAttachedToVisualTree() && !drawer.IsAttachedToVisualTree())
            {
                DisconnectDrawer();
                _host.BottomSheet?.Dismiss(OverlayDismissal.HostClosed);
            }
        });
    }

    private void FinishClose()
    {
        if (_closingDrawerPane is { } pane && pane.IsAnimating(Layoutable.HeightProperty) &&
            TopLevel.GetTopLevel(pane) is { } window)
        {
            window.RequestAnimationFrame(_ =>
            {
                if (_closingDrawerPane == pane)
                {
                    FinishClose();
                }
            });
            return;
        }

        ClearDrawerContent();
    }

    internal void ClearDrawerContent()
    {
        StopObservingLayout();
        _host.Resize.ClearSheetDetent();
        if (BottomSheetDrawer is { } drawer)
        {
            drawer.SetCurrentValue(Visual.IsVisibleProperty, false);
            drawer.SetCurrentValue(DrawerPage.DrawerProperty, null);
            _body?.ClearContent();
        }
    }

    private void StopObservingLayout()
    {
        if (_pendingOpen is { } handler && BottomSheetDrawer is { } drawer)
        {
            drawer.LayoutUpdated -= handler;
            _pendingOpen = null;
        }

        _closingDrawerPane = null;
    }

    internal void DisconnectDrawer()
    {
        StopObservingLayout();
        _host.Resize.ClearSheetDetent();
        if (BottomSheetDrawer is { } drawer)
        {
            _gestureOverride?.Dispose();
            _gestureOverride = null;
            drawer.Closing -= OnDrawerClosing;
            drawer.PropertyChanged -= OnDrawerPropertyChanged;
            drawer.DetachedFromVisualTree -= OnDrawerDetached;
            UpdateTemplates(false);
            BottomSheetDrawer = null;
        }
    }
}

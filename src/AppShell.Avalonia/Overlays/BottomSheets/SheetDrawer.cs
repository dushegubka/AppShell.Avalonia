namespace AppShell.Avalonia.Overlays.BottomSheets;

using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Input;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Overlays.Dismissal;
using global::AppShell.Avalonia.Overlays.Hosting;
using global::AppShell.Avalonia.Overlays.Results;

internal sealed class SheetDrawer
{
    private const string NativeDrawerPanePart = "PART_PaneRoot";

    private const string MissingBottomSheetDrawer =
        "Bottom sheets require a DrawerPage named PART_BottomSheetDrawer in the overlay host template.";

    internal DrawerPage? BottomSheetDrawer { get; private set; }
    private SheetLayout? _layout;
    private Panel? _closingDrawerPane;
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

        _layout = new SheetLayout(_host, drawer);
        drawer.Closing += OnDrawerClosing;
        drawer.PropertyChanged += OnDrawerPropertyChanged;
        drawer.DetachedFromVisualTree += OnDrawerDetached;
        _host.Input.UpdateDismissalControls();
        UpdateDrawer();
    }

    internal void RefreshSheetMeasure()
    {
        if (_host.BottomSheet is not { Detents: null })
        {
            return;
        }

        if (_host.BottomSheetSizing == BottomSheetSizing.Fixed)
        {
            _host.Resize.ClearSheetDetent();
        }

        _layout?.Refresh();
    }

    internal void PrepareBottomSheet(OverlayPresentation presentation)
    {
        _host.ApplyTemplate();
        if (BottomSheetDrawer is not { } drawer || !drawer.IsAttachedToVisualTree())
        {
            throw new InvalidOperationException(MissingBottomSheetDrawer);
        }

        presentation.IsBottomSheet = true;
    }

    internal void UpdateDrawer()
    {
        if (_updatingDrawer || BottomSheetDrawer is not { } drawer)
        {
            return;
        }

        StopObservingDrawerPane();
        var sheet = _host.BottomSheet;
        _updatingDrawer = true;
        try
        {
            drawer.SetCurrentValue(InputElement.IsHitTestVisibleProperty, sheet is not null);
            if (sheet is not null)
            {
                drawer.SetCurrentValue(DrawerPage.DrawerProperty, sheet);
                drawer.SetCurrentValue(Visual.IsVisibleProperty, true);
                _host.Resize.ApplySheetDetent(drawer, sheet);
                _layout?.Refresh();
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
            var pane = !_host.HasDialog && drawer.Drawer is not null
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
        if (_updatingDrawer || args.Cancel || !ReferenceEquals(args.Source, BottomSheetDrawer) ||
            _host.BottomSheet is not { } sheet)
        {
            return;
        }

        // A native close has no source. Only allow it when no input path needs to be distinguished.
        const ModalDismissal NativeInputs = ModalDismissal.Back | ModalDismissal.Escape |
                                            ModalDismissal.Swipe | ModalDismissal.Backdrop;
        var allowNative = _host.Input.EffectiveDismissal.HasFlag(NativeInputs);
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
        if (args.Property == DrawerPage.DrawerTemplateProperty ||
            args.Property == DrawerPage.DrawerHeaderProperty || args.Property == DrawerPage.DrawerFooterProperty ||
            args.Property == DrawerPage.DrawerHeaderTemplateProperty ||
            args.Property == DrawerPage.DrawerFooterTemplateProperty)
        {
            _layout?.InstallTemplates();
        }

        if (args.Property == Visual.BoundsProperty && sender is DrawerPage resized &&
            ReferenceEquals(resized, BottomSheetDrawer) && _host.BottomSheet is { } active)
        {
            if (active.Detents is not null)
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

    private void OnClosingDrawerPaneChanged(object? sender, AvaloniaPropertyChangedEventArgs args)
    {
        if (args.Property == Visual.BoundsProperty && _closingDrawerPane is { Bounds.Height: <= 0 })
        {
            ClearDrawerContent();
        }
    }

    internal void ClearDrawerContent()
    {
        StopObservingDrawerPane();
        _layout?.ClearBody();
        _host.Resize.ClearSheetDetent();
        if (BottomSheetDrawer is { } drawer)
        {
            drawer.SetCurrentValue(Visual.IsVisibleProperty, false);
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

    internal void DisconnectDrawer()
    {
        StopObservingDrawerPane();
        _host.Resize.ClearSheetDetent();
        if (BottomSheetDrawer is { } drawer)
        {
            drawer.Closing -= OnDrawerClosing;
            drawer.PropertyChanged -= OnDrawerPropertyChanged;
            drawer.DetachedFromVisualTree -= OnDrawerDetached;
            _layout?.Disconnect();
            _layout = null;
            BottomSheetDrawer = null;
        }
    }
}

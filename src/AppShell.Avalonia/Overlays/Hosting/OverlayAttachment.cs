namespace AppShell.Avalonia.Overlays.Hosting;

using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Platform;
using global::Avalonia.Controls.Presenters;
using global::AppShell.Avalonia.Overlays.Modals;
using global::AppShell.Avalonia.Overlays.Results;
using global::AppShell.Avalonia.Overlays.Toasts;
using global::Avalonia.Logging;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;

/// <summary>Keeps window subscriptions and the active overlay owner together across reattachments.</summary>
internal sealed class OverlayAttachment
{
    private const string OwnerConflict =
        "AppShellOverlayHost has both Session and Region. Region takes precedence. Set only one of these properties.";

    private readonly AppShellOverlayHost _host;
    private TopLevel? _backHost;
    private IInsetsManager? _insets;
    private bool _inputPaneReportedOpen;
    private bool _inputPaneCheckPending;
    private bool _focusCheckPending;
    private InputPaneAwareDecorator? _overlayViewport;
    private bool _ownerConflictCheckPending;
    private bool _ownerConflictReported;

    internal OverlayAttachment(AppShellOverlayHost host)
    {
        _host = host;
    }

    internal bool HasParentDialogPresenter { get; private set; }

    internal void ConnectTemplate(INameScope scope)
    {
        if (_host.PauseToastsOnHover)
        {
            ToastHover.Update(_host);
        }

        var parent = scope.Find<ContentPresenter>(AppShellOverlayHost.ParentDialogPresenterPart);
        HasParentDialogPresenter = parent is not null;
        if (parent is not null)
        {
            parent.IsEnabled = false;
            parent.IsHitTestVisible = false;
        }

        _host.UpdateParentDialog(_host.Modals.Current);
        OverlayViewport = scope.Find<InputPaneAwareDecorator>("PART_OverlayViewport");
        _host.Drawer.Connect(scope.Find<DrawerPage>(AppShellOverlayHost.BottomSheetDrawerPart));
        if (_host.Modals.Current is { } modal && ModalStack.IsAdaptive(modal))
        {
            _host.Modals.UpdateAdaptiveModal(modal);
        }
        else if (_host.Drawer.BottomSheetDrawer is null && _host.BottomSheet is { } sheet)
        {
            sheet.Dismiss(OverlayDismissal.HostClosed);
        }
    }

    private InputPaneAwareDecorator? OverlayViewport
    {
        get => _overlayViewport;
        set
        {
            if (_overlayViewport?.Child is { } previous)
            {
                previous.SizeChanged -= OnViewportChanged;
            }

            _overlayViewport = value;
            if (value?.Child is { } current)
            {
                current.SizeChanged += OnViewportChanged;
            }
        }
    }

    private void OnViewportChanged(object? sender, SizeChangedEventArgs args)
    {
        if (!_focusCheckPending && args.NewSize.Height < args.PreviousSize.Height &&
            sender is Control { IsKeyboardFocusWithin: true })
        {
            // Canvas children receive their new maximum size after the viewport is arranged.
            _focusCheckPending = true;
            Dispatcher.UIThread.Post(RevealEditor, DispatcherPriority.Loaded);
        }
    }

    private void RevealEditor()
    {
        _focusCheckPending = false;
        if (_overlayViewport?.Child is { } layer && _backHost?.FocusManager?.GetFocusedElement() is Control focused &&
            layer.IsVisualAncestorOf(focused))
        {
            focused.BringIntoView();
        }
    }

    internal OverlayServices? Services { get; private set; }

    internal void VerifyOwner(OverlayServices? next)
    {
        if (!ReferenceEquals(next, Services) && _host.IsAttachedToVisualTree())
        {
            next?.VerifyHost(_host);
        }
    }

    internal Thickness SafeAreaPadding => _insets?.SafeAreaPadding ?? default;

    internal void UpdateOwner()
    {
        Connect(_host.Owner?.Overlays);
        QueueOwnerConflictCheck();
    }

    internal void Attach()
    {
        UpdateOwner();
        _backHost = TopLevel.GetTopLevel(_host);
        if (_backHost is { } topLevel)
        {
            topLevel.BackRequested += _host.Input.OnBackRequested;
        }

        _insets = _backHost?.InsetsManager;
        if (_insets is { } insets)
        {
            insets.SafeAreaChanged += _host.OnSafeAreaChanged;
            if (_backHost?.InputPane is { } pane)
            {
                _inputPaneReportedOpen = pane.State == InputPaneState.Open;
                pane.StateChanged += OnInputPaneChanged;
            }
        }

        _host.UpdateSafeArea();
    }

    internal void Detach()
    {
        if (_insets is { } insets)
        {
            insets.SafeAreaChanged -= _host.OnSafeAreaChanged;
            if (_backHost?.InputPane is { } pane)
            {
                pane.StateChanged -= OnInputPaneChanged;
            }

            _inputPaneReportedOpen = false;
            _insets = null;
        }

        _host.UpdateSafeArea();
        if (_backHost is { } topLevel)
        {
            topLevel.BackRequested -= _host.Input.OnBackRequested;
            _backHost = null;
        }

        Connect(null);
        _ownerConflictReported = false;
    }

    private void OnInputPaneChanged(object? sender, InputPaneStateEventArgs e) =>
        _inputPaneReportedOpen = e.NewState == InputPaneState.Open;

    internal void CheckInputPane()
    {
        if (_inputPaneReportedOpen && !_inputPaneCheckPending &&
            (SheetViewport is not null || OverlayViewport is not null))
        {
            // Android can publish the final insets before starting the keyboard animation.
            // Let the native decorator handle that animation whenever it is delivered.
            _inputPaneCheckPending = true;
            Dispatcher.UIThread.Post(RecoverMissingPaneClose, DispatcherPriority.Loaded);
        }
    }

    private InputPaneAwareDecorator? SheetViewport =>
        _host.Drawer.BottomSheetDrawer?.GetVisualParent() is InputPaneAwareDecorator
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
        ResetViewport(SheetViewport);
        ResetViewport(OverlayViewport);
    }

    private static void ResetViewport(InputPaneAwareDecorator? decorator)
    {
        if (decorator is { Behavior: InputPaneAwareBehavior.Resize })
        {
            // The native target can already be nonzero before the first frame updates Padding.
            decorator.Behavior = InputPaneAwareBehavior.None;
            decorator.Behavior = InputPaneAwareBehavior.Resize;
        }
    }

    private bool HasOwnerConflict => _host.Session is not null && _host.Region is not null;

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
        if (!_host.IsAttachedToVisualTree())
        {
            return;
        }

        var hadConflict = _ownerConflictReported;
        _ownerConflictReported = HasOwnerConflict;
        if (_ownerConflictReported && !hadConflict)
        {
            Logger.TryGet(LogEventLevel.Warning, LogArea.Control)?.Log(_host, OwnerConflict);
        }
    }

    private void Connect(OverlayServices? services)
    {
        var previous = Services;
        if (ReferenceEquals(previous, services))
        {
            return;
        }

        services?.Attach(_host);
        Services = services;
        previous?.Detach(_host);
    }
}

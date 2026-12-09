namespace AppShell.Avalonia.Overlays;
using global::AppShell.Avalonia.Navigation;

using System.Collections.ObjectModel;
using global::Avalonia;
using global::Avalonia.Automation;
using global::Avalonia.Automation.Peers;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Platform;
using global::Avalonia.Controls.Presenters;
using global::Avalonia.Controls.Templates;
using global::Avalonia.Input;
using global::Avalonia.Interactivity;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;

/// <summary>Hosts independent overlay presentations for one shell session.</summary>
public sealed class AppShellOverlayHost : ContentControl
{
    public static readonly StyledProperty<AppShellSession?> SessionProperty =
        AvaloniaProperty.Register<AppShellOverlayHost, AppShellSession?>(nameof(Session));
    public static readonly StyledProperty<IDataTemplate?> DialogTemplateProperty =
        AvaloniaProperty.Register<AppShellOverlayHost, IDataTemplate?>(nameof(DialogTemplate));
    public static readonly StyledProperty<IDataTemplate?> ToastTemplateProperty =
        AvaloniaProperty.Register<AppShellOverlayHost, IDataTemplate?>(nameof(ToastTemplate));
    public static readonly StyledProperty<IDataTemplate?> PopupTemplateProperty =
        AvaloniaProperty.Register<AppShellOverlayHost, IDataTemplate?>(nameof(PopupTemplate));
    public static readonly StyledProperty<bool> ApplySafeAreaPaddingProperty =
        AvaloniaProperty.Register<AppShellOverlayHost, bool>(nameof(ApplySafeAreaPadding));
    public static readonly DirectProperty<AppShellOverlayHost, Thickness> SafeAreaPaddingProperty =
        AvaloniaProperty.RegisterDirect<AppShellOverlayHost, Thickness>(nameof(SafeAreaPadding),
            host => host.SafeAreaPadding);
    public static readonly AttachedProperty<string?> PopupAnchorProperty =
        AvaloniaProperty.RegisterAttached<AppShellOverlayHost, Control, string?>("PopupAnchor");
    public static readonly DirectProperty<AppShellOverlayHost, OverlayPresentation?> DialogProperty =
        AvaloniaProperty.RegisterDirect<AppShellOverlayHost, OverlayPresentation?>(nameof(Dialog), host => host.Dialog);
    public static readonly DirectProperty<AppShellOverlayHost, bool> HasDialogProperty =
        AvaloniaProperty.RegisterDirect<AppShellOverlayHost, bool>(nameof(HasDialog), host => host.HasDialog);
    public static readonly DirectProperty<AppShellOverlayHost, ReadOnlyObservableCollection<OverlayPresentation>> ToastsProperty =
        AvaloniaProperty.RegisterDirect<AppShellOverlayHost, ReadOnlyObservableCollection<OverlayPresentation>>(
            nameof(Toasts), host => host.Toasts);

    private readonly ObservableCollection<OverlayPresentation> _toasts = [];
    private readonly Dictionary<ToastKey, OverlayPresentation> _keyedToasts = [];
    private readonly List<OverlayPresentation> _dialogs = [];
    private OverlayServices? _services;
    private OverlayPresentation? _dialog;
    private OverlayPresentation? _popup;
    private Flyout? _flyout;
    private Control? _anchor;
    private Visual[] _anchorTree = [];
    private PopupAnchorId _anchorId;
    private IInputElement? _previousFocus;
    private TopLevel? _backHost;
    private IInsetsManager? _insets;
    private Thickness _safeAreaPadding;
    private bool _notifyingToastCollection;

    public AppShellOverlayHost()
    {
        Toasts = new ReadOnlyObservableCollection<OverlayPresentation>(_toasts);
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
    public OverlayPresentation? Dialog => _dialog;
    public bool HasDialog => _dialog is not null;
    internal bool HasDismissibleOverlay => TopDismissibleOverlay is not null;
    public ReadOnlyObservableCollection<OverlayPresentation> Toasts { get; }

    private OverlayPresentation? TopDismissibleOverlay =>
        _popup ?? Dialog ?? _toasts.LastOrDefault(static toast => toast.IsBackDismissible);

    public static string? GetPopupAnchor(Control control) => control.GetValue(PopupAnchorProperty);
    public static void SetPopupAnchor(Control control, string? id) => control.SetValue(PopupAnchorProperty, id);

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
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.Key == Key.Escape && TryDismissTop())
        {
            e.Handled = true;
        }

        base.OnKeyDown(e);
    }

    internal void ShowDialog(OverlayPresentation presentation)
    {
        _popup?.Dismiss(OverlayDismissal.Dismissed);
        _dialogs.Add(presentation);
        if (Dialog is null)
        {
            _previousFocus = TopLevel.GetTopLevel(this)?.FocusManager?.GetFocusedElement();
            SetDialog(presentation);
        }
    }

    internal void ShowToast(OverlayPresentation presentation, bool isInteractive = false)
    {
        presentation.IsBackDismissible = isInteractive;
        ChangeToasts(() => _toasts.Add(presentation));
        if (presentation.IsBackDismissible)
        {
            _services?.NotifyChanged();
        }

        AnnounceToast(presentation);
    }

    internal void ShowToast(OverlayPresentation presentation, ToastKey key)
    {
        presentation.ToastKey = key;
        if (_keyedToasts.TryGetValue(key, out var previous))
        {
            var index = _toasts.IndexOf(previous);
            _keyedToasts[key] = presentation;
            try
            {
                ChangeToasts(() => _toasts[index] = presentation);
            }
            finally
            {
                previous.Dismiss(OverlayDismissal.Replaced);
            }
            AnnounceToast(presentation);
            return;
        }

        _keyedToasts.Add(key, presentation);
        ShowToast(presentation);
    }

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
                    .FirstOrDefault(control => ReferenceEquals(control.ItemsSource, Toasts) &&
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
        var anchor = this.GetVisualDescendants().OfType<Control>()
            .Where(control => control.IsEffectivelyVisible && control.IsEffectivelyEnabled &&
                string.Equals(GetPopupAnchor(control), id.Value, StringComparison.Ordinal))
            .Take(2).ToArray();
        if (string.IsNullOrEmpty(id.Value) || anchor.Length != 1)
        {
            presentation.Dismiss(OverlayDismissal.AnchorUnavailable);
            return;
        }

        _popup?.Dismiss(OverlayDismissal.Dismissed);
        _popup = presentation;
        _anchor = anchor[0];
        _anchorId = id;
        _anchorTree = [_anchor, .. _anchor.GetVisualAncestors()];
        foreach (var visual in _anchorTree)
        {
            visual.PropertyChanged += OnAnchorPropertyChanged;
        }

        _anchor.DetachedFromVisualTree += OnAnchorDetached;
        var flyout = new Flyout
        {
            Content = PopupTemplate is null ? presentation.Content : presentation,
            ContentTemplate = PopupTemplate
        };
        _flyout = flyout;
        flyout.Closed += OnPopupClosed;
        try
        {
            flyout.ShowAt(_anchor);
            _services?.NotifyChanged();
        }
        catch
        {
            ClosePopup();
            throw;
        }
    }

    internal void RemovePresentation(OverlayPresentation presentation)
    {
        if (ReferenceEquals(_popup, presentation))
        {
            ClosePopup();
        }
        else if (_dialogs.Remove(presentation))
        {
            if (ReferenceEquals(Dialog, presentation))
            {
                SetDialog(_dialogs.FirstOrDefault());
                if (!HasDialog && _previousFocus is { } focus)
                {
                    _previousFocus = null;
                    if (focus is Control { IsEffectivelyEnabled: true, IsEffectivelyVisible: true } control &&
                        ReferenceEquals(TopLevel.GetTopLevel(control), TopLevel.GetTopLevel(this)))
                    {
                        focus.Focus();
                    }
                }
            }
        }
        else
        {
            RemoveToast(presentation);
        }
    }

    private void RemoveToast(OverlayPresentation presentation)
    {
        var wasBackDismissible = presentation.IsBackDismissible;
        presentation.IsBackDismissible = false;
        if (_notifyingToastCollection)
        {
            Dispatcher.UIThread.Post(() => RemoveToast(presentation));
        }
        else
        {
            if (presentation.ToastKey is { } key &&
                _keyedToasts.TryGetValue(key, out var current) && ReferenceEquals(current, presentation))
            {
                _keyedToasts.Remove(key);
            }

            ChangeToasts(() => _toasts.Remove(presentation));
        }

        if (wasBackDismissible)
        {
            _services?.NotifyChanged();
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
        active?.Dismiss(OverlayDismissal.Dismissed);
        return active is not null;
    }

    internal void ClosePresentations()
    {
        _previousFocus = null;
        _popup?.Dismiss(OverlayDismissal.HostClosed);
        foreach (var dialog in _dialogs.ToArray())
        {
            dialog.Dismiss(OverlayDismissal.HostClosed);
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

    private void SetDialog(OverlayPresentation? dialog)
    {
        var hadDialog = HasDialog;
        SetAndRaise(DialogProperty, ref _dialog, dialog);
        if (hadDialog != HasDialog)
        {
            RaisePropertyChanged(HasDialogProperty, hadDialog, HasDialog);
            _services?.NotifyChanged();
        }

        if (dialog is not null)
        {
            Dispatcher.UIThread.Post(() =>
            {
                if (ReferenceEquals(Dialog, dialog))
                {
                    var visible = this.GetVisualDescendants().OfType<Control>()
                        .Where(control => control.IsEffectivelyVisible && control.IsEffectivelyEnabled);
                    var presenter = visible.OfType<ContentPresenter>()
                        .FirstOrDefault(control => ReferenceEquals(control.Content, dialog)) ??
                        visible.FirstOrDefault(control => control.Name == "DialogPresenter");
                    var target = presenter?.GetVisualDescendants().OfType<Control>()
                        .FirstOrDefault(control => control.Focusable && control.IsEffectivelyEnabled && control.IsEffectivelyVisible);
                    (target ?? presenter)?.Focus();
                }
            }, DispatcherPriority.Loaded);
        }
    }

    private void OnAnchorDetached(object? sender, VisualTreeAttachmentEventArgs e) =>
        _popup?.Dismiss(OverlayDismissal.AnchorUnavailable);

    private void OnBackRequested(object? sender, RoutedEventArgs e)
    {
        if (!e.Handled && TryDismissTop())
        {
            e.Handled = true;
        }
    }

    private void OnAnchorPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        var hidden = e.Property == Visual.IsVisibleProperty && e.NewValue is false;
        var disabled = ReferenceEquals(sender, _anchor) &&
            e.Property == IsEffectivelyEnabledProperty && e.NewValue is false;
        var renamed = e.Property == PopupAnchorProperty && sender is Control control &&
            ReferenceEquals(control, _anchor) && !string.Equals(GetPopupAnchor(control), _anchorId.Value, StringComparison.Ordinal);
        if (hidden || disabled || renamed)
        {
            _popup?.Dismiss(OverlayDismissal.AnchorUnavailable);
        }
    }

    private void OnPopupClosed(object? sender, EventArgs e) => _popup?.Dismiss(OverlayDismissal.Dismissed);

    private void ClosePopup()
    {
        _popup = null;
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
            flyout.Closed -= OnPopupClosed;
            flyout.Hide();
        }

        _services?.NotifyChanged();
    }
}

namespace AppShell.Avalonia.Overlays.Hosting;

using global::AppShell.Avalonia.Notifications;
using System.ComponentModel;
using System.Windows.Input;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Controls.Templates;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Overlays.Dialogs;
using global::AppShell.Avalonia.Overlays.Dismissal;
using global::AppShell.Avalonia.Overlays.Modals;
using global::AppShell.Avalonia.Overlays.Results;
using global::AppShell.Avalonia.Overlays.Toasts;

/// <summary>Content and dismissal action exposed to the host's data templates.</summary>
public sealed class OverlayPresentation : INotifyPropertyChanged
{
    private IOverlayCompletion? _completion;
    private Control? _contentView;
    private Decorator? _contentOwner;
    private readonly ToastState? _toast;
    private readonly ModalState? _modal;

    private readonly int _hostVersion;

    internal OverlayPresentation(object content, IOverlayCompletion completion, OverlayKind kind, int hostVersion)
    {
        _hostVersion = hostVersion;
        Content = content;
        _completion = completion;
        if (kind is OverlayKind.TextToast or OverlayKind.InteractiveToast)
        {
            _toast = new ToastState();
        }
        else
        {
            _modal = new ModalState();
        }
    }

    internal bool IsToast => _toast is not null;
    internal ToastState Toast => _toast ?? throw new InvalidOperationException();
    internal ModalState Modal => _modal ?? throw new InvalidOperationException();

    public object Content { get; private set; }
    public event PropertyChangedEventHandler? PropertyChanged;

    internal ScrollBarVisibility FormScrollBarVisibility =>
        Content is ConfirmationPrompt || IsToast && !HasToastPosition
            ? ScrollBarVisibility.Disabled
            : ScrollBarVisibility.Auto;

    public bool CanResizeBottomSheet => _modal?.Detents is not null;
    public bool HasProgress => _toast?.Progress is not null;
    public double Progress => _toast?.Progress ?? 0;

    internal void UpdateToastContent(string message, double? progress)
    {
        var changedContent = !Equals(Content, message);
        var changedProgress = Toast.Progress != progress;
        var changedVisibility = HasProgress != progress.HasValue;
        Content = message;
        Toast.Progress = progress;

        if (changedContent)
        {
            if (_contentView is ContentControl presenter)
            {
                presenter.Content = message;
            }

            ObserverDelivery.Notify(PropertyChanged, this, nameof(Content));
        }

        if (changedProgress)
        {
            ObserverDelivery.Notify(PropertyChanged, this, nameof(Progress));
        }

        if (changedVisibility)
        {
            ObserverDelivery.Notify(PropertyChanged, this, nameof(HasProgress));
        }
    }

    internal bool IsClosed => _completion is null;
    internal Action? OnPresented { private get; set; }

    internal void NotifyPresented()
    {
        var callback = OnPresented;
        OnPresented = null;
        callback?.Invoke();
    }

    public bool HasToastPosition => _toast?.Position is not null;
    public Point ToastPosition => _toast?.Position ?? default;

    public ICommand DismissCommand => field ??= new OverlayCommand(() =>
    {
        if (ShowCloseButton && !IsClosed && IsDismissalActive)
        {
            RequestDismiss(OverlayDismissal.Dismissed, ModalDismissTrigger.CloseButton);
        }
    });

    public bool ShowCloseButton { get; private set; } = true;
    internal bool IsDismissalActive { get; set; } = true;

    internal ICommand FormDismissCommand => field ??= new OverlayCommand(() =>
    {
        if (IsDismissalActive && !IsClosed)
        {
            RequestDismiss(OverlayDismissal.Dismissed, ModalDismissTrigger.Command);
        }
    });

    internal Control? Form { get; private set; }
    internal event Action? FormReady;

    internal void SetCloseButtonVisible(bool visible)
    {
        if (ShowCloseButton != visible)
        {
            ShowCloseButton = visible;
            ObserverDelivery.Notify(PropertyChanged, this, nameof(ShowCloseButton));
        }
    }

    internal void PresentContent(Decorator owner)
    {
        if (_contentOwner is { } previous && !ReferenceEquals(previous, owner))
        {
            previous.Child = null;
        }

        _contentOwner = owner;
        owner.Child = _contentView ??= BuildContentView(owner);
        FormReady?.Invoke();
    }

    private Control BuildContentView(Decorator owner)
    {
        if (_modal?.Services is not null)
        {
            if (Content is Control control)
            {
                Form = control;
                return control;
            }

            // Materialize the form once. The native presenters can find and build a
            // fresh data template when a control changes its logical parent.
            if (owner.FindDataTemplate(Content)?.Build(Content) is { } view)
            {
                Form = view;
                return new Border { Child = view, DataContext = Content };
            }
        }

        return new ContentControl { Content = Content };
    }

    internal bool ContainsContentView(Control control) =>
        ReferenceEquals(control, _contentView) || control.GetVisualAncestors().Contains(_contentView);

    internal void ReleaseContent(Decorator owner)
    {
        if (ReferenceEquals(_contentOwner, owner))
        {
            _contentOwner = null;
            owner.Child = null;
        }
    }

    internal bool CanMount(AppShellOverlayHost host, OverlayServices? services)
    {
        if (IsClosed)
        {
            return false;
        }

        if (services is null || services.HostVersion != _hostVersion ||
            !ReferenceEquals(services, host.Services) || !ReferenceEquals(services.Host, host))
        {
            Dismiss(OverlayDismissal.HostClosed);
            return false;
        }

        return true;
    }

    internal void RequestDismiss(OverlayDismissal reason,
        ModalDismissTrigger trigger = ModalDismissTrigger.Programmatic)
    {
        if (_modal?.Guard is { } guard)
        {
            guard.Request(reason, trigger);
        }
        else
        {
            Dismiss(reason);
        }
    }

    internal void Dismiss(OverlayDismissal reason) => _completion?.Close(reason);

    internal void Fail(Exception exception) => _completion?.Fail(exception);

    internal void Detach()
    {
        _completion = null;
        OnPresented = null;
    }
}

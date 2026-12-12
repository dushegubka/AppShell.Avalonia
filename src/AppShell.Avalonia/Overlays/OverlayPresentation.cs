namespace AppShell.Avalonia.Overlays;

using System.ComponentModel;
using System.Windows.Input;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Templates;
using global::Avalonia.VisualTree;

/// <summary>Content and dismissal action exposed to the host's data templates.</summary>
public sealed class OverlayPresentation : INotifyPropertyChanged
{
    private readonly Action<OverlayDismissal> _dismiss;
    private Control? _contentView;
    private Decorator? _contentOwner;
    private double? _progress;

    internal OverlayPresentation(object content, Action<OverlayDismissal> dismiss)
    {
        Content = content;
        _dismiss = dismiss;
        DismissCommand = new OverlayCommand(() =>
        {
            if (ShowCloseButton && !IsClosed && IsDismissalActive)
            {
                RequestDismiss(OverlayDismissal.Dismissed, ModalDismissTrigger.CloseButton);
            }
        });
    }

    public object Content { get; private set; }
    public event PropertyChangedEventHandler? PropertyChanged;

    internal BottomSheetDetents? Detents { get; set; }
    internal int DetentIndex { get; set; }
    public bool CanResizeBottomSheet => Detents is not null;

    public bool HasProgress => _progress.HasValue;
    public double Progress => _progress.GetValueOrDefault();

    internal void UpdateToastContent(string message, double? progress)
    {
        var changedContent = !Equals(Content, message);
        var changedProgress = _progress != progress;
        var changedVisibility = HasProgress != progress.HasValue;
        Content = message;
        _progress = progress;

        if (changedContent)
        {
            if (_contentView is ContentControl presenter)
            {
                presenter.Content = message;
            }

            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Content)));
        }

        if (changedProgress)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Progress)));
        }

        if (changedVisibility)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(HasProgress)));
        }
    }
    internal ToastKey? ToastKey { get; set; }
    internal long ToastArrivalOrder { get; set; }
    internal ToastLifetime? ToastLifetime { get; set; }
    internal bool IsBackDismissible { get; set; }
    internal bool IsClosed { get; set; }
    internal ModalDismissalGuard? DismissalGuard { get; set; }
    internal OverlayServices? ModalServices { get; set; }
    internal OverlayPresentation? ModalParent { get; set; }
    internal Control? ModalParentFocus { get; set; }
    internal ParentModalVisibility ParentVisibility { get; set; }
    internal bool IsBottomSheet { get; set; }
    internal ModalPresentation.Adaptive? AdaptivePresentation { get; set; }
    internal ModalPresentation.AnchoredAdaptive? AnchoredPresentation { get; set; }
    internal bool AnchorWasLost { get; set; }
    internal PopupAnchorId? SuspendedAnchor { get; set; }
    internal Action<Exception>? PresentationFailed { get; set; }
    internal Point? RequestedToastPosition { get; set; }
    public bool HasToastPosition => RequestedToastPosition.HasValue;
    public Point ToastPosition => RequestedToastPosition.GetValueOrDefault();
    public ICommand DismissCommand { get; }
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
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ShowCloseButton)));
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
        if (ModalServices is not null)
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

    internal void RequestDismiss(OverlayDismissal reason, ModalDismissTrigger trigger = ModalDismissTrigger.Programmatic)
    {
        if (DismissalGuard is { } guard)
        {
            guard.Request(reason, trigger);
        }
        else
        {
            Dismiss(reason);
        }
    }

    internal void Dismiss(OverlayDismissal reason) => _dismiss(reason);
}

public sealed class ConfirmationPrompt
{
    internal ConfirmationPrompt(OverlayContext<string, bool> context)
    {
        Message = context.Input;
        ConfirmCommand = new OverlayCommand(() => context.Complete(true));
        CancelCommand = new OverlayCommand(context.Cancel);
    }

    public string Message { get; }
    public ICommand ConfirmCommand { get; }
    public ICommand CancelCommand { get; }
}

internal sealed class OverlayCommand : ICommand
{
    private readonly Action _execute;

    public OverlayCommand(Action execute)
    {
        _execute = execute;
    }

    public event EventHandler? CanExecuteChanged
    {
        add { }
        remove { }
    }

    public bool CanExecute(object? parameter) => true;
    public void Execute(object? parameter) => _execute();
}

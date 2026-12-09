namespace AppShell.Avalonia.Overlays;

using System.Windows.Input;

/// <summary>Content and dismissal action exposed to the host's data templates.</summary>
public sealed class OverlayPresentation
{
    private readonly Action<OverlayDismissal> _dismiss;

    internal OverlayPresentation(object content, Action<OverlayDismissal> dismiss)
    {
        Content = content;
        _dismiss = dismiss;
        DismissCommand = new OverlayCommand(() => dismiss(OverlayDismissal.Dismissed));
    }

    public object Content { get; }
    internal ToastKey? ToastKey { get; set; }
    internal bool IsBackDismissible { get; set; }
    internal bool IsBottomSheet { get; set; }
    public ICommand DismissCommand { get; }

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

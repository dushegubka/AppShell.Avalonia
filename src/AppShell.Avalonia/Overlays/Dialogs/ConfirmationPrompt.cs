namespace AppShell.Avalonia.Overlays;

using global::AppShell.Avalonia.Overlays.Hosting;
using System.Windows.Input;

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

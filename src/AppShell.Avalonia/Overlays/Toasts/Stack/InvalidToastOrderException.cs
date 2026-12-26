namespace AppShell.Avalonia.Overlays.Toasts.Stack;

internal sealed class InvalidToastOrderException : InvalidOperationException
{
    public InvalidToastOrderException() : base(ToastOrdering.InvalidToastOrder)
    {
    }

    public InvalidToastOrderException(Exception error) : base(error.Message, error)
    {
    }
}

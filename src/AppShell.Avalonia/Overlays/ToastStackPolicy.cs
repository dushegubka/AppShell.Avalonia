namespace AppShell.Avalonia.Overlays;

using global::Avalonia;

/// <summary>The information available to a policy when scheduling a toast.</summary>
public readonly record struct ToastStackItem(object Content, ToastKey? Key, bool IsInteractive, Point? Position);

/// <summary>Controls the order and displacement of toasts within the host's limits.</summary>
public abstract class ToastStackPolicy
{
    public static ToastStackPolicy InteractiveFirst { get; } = new InteractiveFirstPolicy();
    public static ToastStackPolicy Fifo { get; } = new FifoPolicy();

    /// <summary>Higher values are admitted first. Equal values are served in arrival order.</summary>
    public abstract int GetPriority(ToastStackItem toast);

    /// <summary>Allows a higher-priority pending toast to put a visible toast back in the queue.</summary>
    public virtual bool CanPreempt(ToastStackItem incoming, ToastStackItem visible) => !visible.IsInteractive;

    private sealed class InteractiveFirstPolicy : ToastStackPolicy
    {
        public override int GetPriority(ToastStackItem toast) => toast.IsInteractive ? 1 : 0;
    }

    private sealed class FifoPolicy : ToastStackPolicy
    {
        public override int GetPriority(ToastStackItem toast) => 0;
    }
}

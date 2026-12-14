namespace AppShell.Avalonia.Overlays.Toasts.Stack;

/// <summary>Controls scheduling and displacement within the host's limits.</summary>
public interface IToastOrderPolicy : IToastStackPolicy
{
    /// <summary>Returns every supplied visible and waiting toast exactly once, in preferred order.</summary>
    IEnumerable<ToastStackItem> Order(IReadOnlyList<ToastStackItem> toasts);

    /// <summary>Allows a pending toast to put a later-ranked visible toast back in the queue.</summary>
    bool CanPreempt(ToastStackItem incoming, ToastStackItem visible);
}

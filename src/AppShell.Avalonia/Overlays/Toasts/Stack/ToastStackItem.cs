namespace AppShell.Avalonia.Overlays.Toasts.Stack;

using global::Avalonia;

/// <summary>The information available to a policy when scheduling a toast.</summary>
public readonly record struct ToastStackItem(object Content, ToastKey? Key, bool IsInteractive, Point? Position)
{
    /// <summary>The original arrival order in this host, preserved when a toast is resumed or replaced by key.</summary>
    public long ArrivalOrder { get; init; }
}

namespace AppShell.Avalonia.Overlays.Toasts.Stack;

using global::AppShell.Avalonia.Overlays.Hosting;

internal record struct OrderedToast(
    OverlayPresentation Presentation,
    ToastStackItem Item,
    LinkedListNode<OverlayPresentation>? PendingNode,
    bool IsVisible);

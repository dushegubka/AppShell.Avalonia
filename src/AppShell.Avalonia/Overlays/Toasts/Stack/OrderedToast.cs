namespace AppShell.Avalonia.Overlays.Toasts.Stack;

internal record struct OrderedToast(
    OverlayPresentation Presentation,
    ToastStackItem Item,
    LinkedListNode<OverlayPresentation>? PendingNode,
    bool IsVisible);

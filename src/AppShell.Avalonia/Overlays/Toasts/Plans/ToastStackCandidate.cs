namespace AppShell.Avalonia.Overlays.Toasts.Plans;

using global::Avalonia;

/// <summary>Metadata for one matching toast. PolicyData is an optional immutable application value.</summary>
public readonly record struct ToastStackCandidate(
    ToastId Id,
    long ArrivalOrder,
    ToastKey? Key,
    bool IsInteractive,
    bool IsVisible,
    Point? Position,
    object? PolicyData);

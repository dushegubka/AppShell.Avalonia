namespace AppShell.Avalonia.Overlays;

using global::Avalonia;

/// <summary>Identifies a logical toast within one overlay host.</summary>
public readonly record struct ToastId(long Value);

/// <summary>Controls where a toast plan is calculated.</summary>
public enum ToastStackExecution
{
    Inline,
    Background
}

/// <summary>Metadata for one matching toast. PolicyData is an optional immutable application value.</summary>
public readonly record struct ToastStackCandidate(
    ToastId Id, long ArrivalOrder, ToastKey? Key, bool IsInteractive, bool IsVisible, Point? Position, object? PolicyData);

/// <summary>A stable snapshot of the visible and waiting toasts selected by the policy.</summary>
public sealed record ToastStackSnapshot(IReadOnlyList<ToastStackCandidate> Items);

/// <summary>Chooses display order and final dismissals. Omitted toasts wait for a later plan.</summary>
public sealed record ToastStackPlan(IReadOnlyList<ToastId> ShowInOrder, IReadOnlyList<ToastId> Dismiss);

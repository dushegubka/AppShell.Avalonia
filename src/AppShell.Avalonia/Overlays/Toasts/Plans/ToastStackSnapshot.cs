namespace AppShell.Avalonia.Overlays;

/// <summary>A stable snapshot of the visible and waiting toasts selected by the policy.</summary>
public sealed record ToastStackSnapshot(IReadOnlyList<ToastStackCandidate> Items);

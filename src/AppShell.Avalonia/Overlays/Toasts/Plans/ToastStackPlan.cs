namespace AppShell.Avalonia.Overlays;

/// <summary>Chooses display order and final dismissals. Omitted toasts wait for a later plan.</summary>
public sealed record ToastStackPlan(IReadOnlyList<ToastId> ShowInOrder, IReadOnlyList<ToastId> Dismiss);

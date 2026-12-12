namespace AppShell.Avalonia.Overlays.Toasts.Plans;

/// <summary>Chooses display order and final dismissals. Omitted toasts wait for a later plan.</summary>
public sealed record ToastStackPlan(IReadOnlyList<ToastId> ShowInOrder, IReadOnlyList<ToastId> Dismiss);

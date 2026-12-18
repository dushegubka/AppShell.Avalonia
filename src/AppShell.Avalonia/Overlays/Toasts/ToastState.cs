namespace AppShell.Avalonia.Overlays.Toasts;

using global::Avalonia;

internal sealed class ToastState
{
    internal ToastKey? Key { get; set; }
    internal long ArrivalOrder { get; set; }
    internal ToastLifetime? Lifetime { get; set; }
    internal bool IsInteractive { get; set; }
    internal double? Progress { get; set; }
    internal Point? Position { get; set; }
}

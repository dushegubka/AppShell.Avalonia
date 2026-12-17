namespace AppShell.Avalonia.Overlays.Toasts;

using System.ComponentModel;
using global::Avalonia;
using Results;

/// <summary>Source compatibility for callers using text before position.</summary>
[EditorBrowsable(EditorBrowsableState.Never)]
public static class ToastServiceExtensions
{
    extension(IToastService toasts)
    {
        [EditorBrowsable(EditorBrowsableState.Never)]
        public Task<OverlayDismissal> ShowAtAsync(string message, Point position, TimeSpan? duration = null,
            CancellationToken cancellationToken = default) =>
            toasts.ShowAtAsync(position, message, duration, cancellationToken);

        [EditorBrowsable(EditorBrowsableState.Never)]
        public Task<OverlayDismissal> ShowAtAsync(ToastKey key, string message, Point position,
            TimeSpan? duration = null, CancellationToken cancellationToken = default) =>
            toasts.ShowAtAsync(position, key, message, duration, cancellationToken);
    }
}

namespace AppShell.Avalonia.Overlays.Toasts;

using global::Avalonia;
using global::AppShell.Avalonia.Overlays.Results;

public static class ToastServiceExtensions
{
    extension(IToastService toasts)
    {
        /// <summary>Queue a text notification with the default duration.</summary>
        public void Notify(string message, CancellationToken cancellationToken) =>
            toasts.Notify(message, duration: null, cancellationToken);

        /// <summary>Show a text toast with the default duration.</summary>
        public Task<OverlayDismissal> ShowAsync(string message, CancellationToken cancellationToken) =>
            toasts.ShowAsync(message, duration: null, cancellationToken);

        /// <summary>Show a positioned text toast with the default duration.</summary>
        public Task<OverlayDismissal>
            ShowAtAsync(Point position, string message, CancellationToken cancellationToken) =>
            toasts.ShowAtAsync(position, message, duration: null, cancellationToken);
    }
}

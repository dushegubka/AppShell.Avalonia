namespace AppShell.Avalonia.Tests.Overlays.Toasts;

using global::Avalonia;
using global::AppShell.Avalonia.Overlays.Registration;
using global::AppShell.Avalonia.Overlays.Results;
using global::AppShell.Avalonia.Overlays.Toasts;

internal sealed class RecordingToastService : IToastService
{
    internal (string Message, ToastKey? Key, Point? Position, TimeSpan? Duration, CancellationToken Token) LastText
    {
        get;
        private set;
    }

    public Task<OverlayDismissal> ShowTextAsync(string message, ToastKey? key, Point? position, TimeSpan? duration,
        CancellationToken cancellationToken)
    {
        LastText = (message, key, position, duration, cancellationToken);
        return Task.FromResult(OverlayDismissal.Dismissed);
    }

    public Task<OverlayResult<TResult>> ShowContentAsync<TInput, TResult>(TInput input,
        Func<OverlayContext<TInput, TResult>, object> contentFactory, Point? position, TimeSpan? duration,
        CancellationToken cancellationToken) =>
        Task.FromResult<OverlayResult<TResult>>(new OverlayResult<TResult>.Closed(OverlayDismissal.Dismissed));

    public Task<OverlayResult<TResult>> ShowRegisteredAsync<TInput, TResult>(ShellOverlayTarget<TInput, TResult> target,
        TInput input, Point? position, TimeSpan? duration, CancellationToken cancellationToken) =>
        Task.FromResult<OverlayResult<TResult>>(new OverlayResult<TResult>.Closed(OverlayDismissal.Dismissed));

    public Task<bool> UpdateAsync(ToastKey key, string message, TimeSpan? duration, double? progress,
        CancellationToken cancellationToken) =>
        Task.FromResult(true);
}

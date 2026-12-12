namespace AppShell.Avalonia.Overlays.Toasts;

using System.Runtime.CompilerServices;
using global::Avalonia;
using global::AppShell.Avalonia.Overlays.Registration;
using global::AppShell.Avalonia.Overlays.Results;

public interface IToastService
{
    [OverloadResolutionPriority(-1)]
    Task<OverlayResult<TResult>> ShowAsync<TInput, TResult>(ShellOverlayTarget<TInput, TResult> target, TInput input,
        TimeSpan? duration = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();

    [OverloadResolutionPriority(-1)]
    Task<OverlayResult<TResult>> ShowAtAsync<TInput, TResult>(Point position,
        ShellOverlayTarget<TInput, TResult> target,
        TInput input, TimeSpan? duration = null, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();

    Task<OverlayDismissal> Show(string message, TimeSpan? duration = null,
        CancellationToken cancellationToken = default);

    Task<OverlayDismissal> Show(ToastKey key, string message, TimeSpan? duration = null,
        CancellationToken cancellationToken = default);

    /// <summary>Updates a visible or queued keyed toast. A supplied duration replaces its remaining visible time.</summary>
    /// <param name="key">The key of the toast in this session.</param>
    /// <param name="message">The new text.</param>
    /// <param name="duration">An optional replacement for the remaining visible time.</param>
    /// <param name="progress">A fraction from zero to one. Null hides progress.</param>
    /// <param name="cancellationToken">Cancels the pending update.</param>
    Task<bool> UpdateAsync(ToastKey key, string message, TimeSpan? duration = null, double? progress = null,
        CancellationToken cancellationToken = default) => throw new NotSupportedException();

    Task<OverlayResult<TResult>> ShowAsync<TInput, TResult>(TInput input,
        Func<OverlayContext<TInput, TResult>, object> contentFactory, TimeSpan? duration = null,
        CancellationToken cancellationToken = default);

    /// <summary>Positions a toast from the overlay host's top-left safe-area corner in layout units.</summary>
    Task<OverlayDismissal> ShowAt(string message, Point position, TimeSpan? duration = null,
        CancellationToken cancellationToken = default) => throw new NotSupportedException();

    Task<OverlayDismissal> ShowAt(ToastKey key, string message, Point position, TimeSpan? duration = null,
        CancellationToken cancellationToken = default) => throw new NotSupportedException();

    Task<OverlayResult<TResult>> ShowAtAsync<TInput, TResult>(Point position, TInput input,
        Func<OverlayContext<TInput, TResult>, object> contentFactory, TimeSpan? duration = null,
        CancellationToken cancellationToken = default) => throw new NotSupportedException();
}

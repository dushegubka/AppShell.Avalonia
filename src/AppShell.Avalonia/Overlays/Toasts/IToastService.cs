namespace AppShell.Avalonia.Overlays.Toasts;

using System.Runtime.CompilerServices;
using global::Avalonia;
using global::AppShell.Avalonia.Overlays.Registration;
using global::AppShell.Avalonia.Overlays.Results;

public interface IToastService
{
    /// <summary>Queue a text notification and return without waiting for dismissal.</summary>
    /// <remarks>Uses the usual stack policy, capacity and owner lifetime. Use ShowAsync to observe
    /// dismissal or queue rejection. Invalid arguments are rejected synchronously.</remarks>
    void Notify(string message, TimeSpan? duration = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(message);
        if (duration is { } time && !ToastLifetime.IsValidDuration(time))
        {
            throw new ArgumentOutOfRangeException(nameof(duration));
        }

        var operation = ShowAsync(message, duration, cancellationToken);
        if (!operation.IsCompletedSuccessfully)
        {
            _ = ObserveAsync(operation);
        }
    }

    private static async Task ObserveAsync(Task<OverlayDismissal> operation)
    {
        try
        {
            await operation.ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (operation.IsCanceled)
        {
            // The caller or owner ended the notification.
        }
        catch (Exception error)
        {
            global::AppShell.Avalonia.Notifications.ObserverDelivery.Report(error);
        }
    }

    [OverloadResolutionPriority(-1)]
    Task<OverlayResult<TResult>> ShowAsync<TInput, TResult>(ShellOverlayTarget<TInput, TResult> target, TInput input,
        TimeSpan? duration = null, CancellationToken cancellationToken = default) =>
        ShowRegisteredAsync(target, input, null, duration, cancellationToken);

    [OverloadResolutionPriority(-1)]
    Task<OverlayResult<TResult>> ShowAtAsync<TInput, TResult>(Point position,
        ShellOverlayTarget<TInput, TResult> target,
        TInput input, TimeSpan? duration = null, CancellationToken cancellationToken = default) =>
        ShowRegisteredAsync(target, input, position, duration, cancellationToken);

    /// <summary>Completes when the toast closes, or immediately with QueueFull when no queue slot is available.</summary>
    Task<OverlayDismissal> ShowAsync(string message, TimeSpan? duration = null,
        CancellationToken cancellationToken = default) =>
        ShowTextAsync(message, null, null, duration, cancellationToken);

    Task<OverlayDismissal> ShowAsync(ToastKey key, string message, TimeSpan? duration = null,
        CancellationToken cancellationToken = default) =>
        ShowTextAsync(message, key, null, duration, cancellationToken);

    /// <summary>Updates a visible or queued keyed toast. A supplied duration replaces its remaining visible time.</summary>
    /// <param name="key">The key of the toast in this session.</param>
    /// <param name="message">The new text.</param>
    /// <param name="duration">An optional replacement for the remaining visible time.</param>
    /// <param name="progress">A fraction from zero to one. Null hides progress.</param>
    /// <param name="cancellationToken">Cancels the pending update.</param>
    Task<bool> UpdateAsync(ToastKey key, string message, TimeSpan? duration = null, double? progress = null,
        CancellationToken cancellationToken = default);

    Task<OverlayResult<TResult>> ShowAsync<TInput, TResult>(TInput input,
        Func<OverlayContext<TInput, TResult>, object> contentFactory, TimeSpan? duration = null,
        CancellationToken cancellationToken = default) =>
        ShowContentAsync(input, contentFactory, null, duration, cancellationToken);

    /// <summary>Positions a toast from the overlay host's top-left safe-area corner in layout units.</summary>
    Task<OverlayDismissal> ShowAtAsync(Point position, string message, TimeSpan? duration = null,
        CancellationToken cancellationToken = default) =>
        ShowTextAsync(message, null, position, duration, cancellationToken);

    /// <summary>Position a keyed toast. Reusing the key replaces the preceding toast in this session.</summary>
    Task<OverlayDismissal> ShowAtAsync(Point position, ToastKey key, string message, TimeSpan? duration = null,
        CancellationToken cancellationToken = default) =>
        ShowTextAsync(message, key, position, duration, cancellationToken);

    Task<OverlayResult<TResult>> ShowAtAsync<TInput, TResult>(Point position, TInput input,
        Func<OverlayContext<TInput, TResult>, object> contentFactory, TimeSpan? duration = null,
        CancellationToken cancellationToken = default) =>
        ShowContentAsync(input, contentFactory, position, duration, cancellationToken);

    /// <summary>Show a text toast with an optional replacement key and position.</summary>
    Task<OverlayDismissal> ShowTextAsync(string message, ToastKey? key, Point? position, TimeSpan? duration,
        CancellationToken cancellationToken);

    /// <summary>Show an interactive toast from a caller-supplied content factory.</summary>
    Task<OverlayResult<TResult>> ShowContentAsync<TInput, TResult>(TInput input,
        Func<OverlayContext<TInput, TResult>, object> contentFactory, Point? position, TimeSpan? duration,
        CancellationToken cancellationToken);

    /// <summary>Show an interactive toast from a registered form address.</summary>
    Task<OverlayResult<TResult>> ShowRegisteredAsync<TInput, TResult>(ShellOverlayTarget<TInput, TResult> target,
        TInput input, Point? position, TimeSpan? duration, CancellationToken cancellationToken);
}

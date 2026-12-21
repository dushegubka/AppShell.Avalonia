namespace AppShell.Avalonia.Overlays.Popups;

using System.Runtime.CompilerServices;
using global::AppShell.Avalonia.Overlays.Registration;
using global::AppShell.Avalonia.Overlays.Results;

public interface IPopupService
{
    /// <summary>Shows a registered form at the control identified by <paramref name="anchor"/>.</summary>
    /// <exception cref="ArgumentException"><paramref name="anchor"/> is the default <see cref="PopupAnchorId"/>.</exception>
    [OverloadResolutionPriority(-1)]
    Task<OverlayResult<TResult>> ShowAsync<TInput, TResult>(PopupAnchorId anchor,
        ShellOverlayTarget<TInput, TResult> target,
        TInput input, CancellationToken cancellationToken = default);

    /// <summary>Shows content at the control identified by <paramref name="anchor"/>.</summary>
    /// <exception cref="ArgumentException"><paramref name="anchor"/> is the default <see cref="PopupAnchorId"/>.</exception>
    Task<OverlayResult<TResult>> ShowAsync<TInput, TResult>(PopupAnchorId anchor, TInput input,
        Func<OverlayContext<TInput, TResult>, object> contentFactory, CancellationToken cancellationToken = default);
}

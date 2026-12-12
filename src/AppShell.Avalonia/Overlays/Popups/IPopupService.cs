namespace AppShell.Avalonia.Overlays.Popups;

using System.Runtime.CompilerServices;
using global::AppShell.Avalonia.Overlays.Registration;
using global::AppShell.Avalonia.Overlays.Results;

public interface IPopupService
{
    [OverloadResolutionPriority(-1)]
    Task<OverlayResult<TResult>> ShowAsync<TInput, TResult>(PopupAnchorId anchor,
        ShellOverlayTarget<TInput, TResult> target,
        TInput input, CancellationToken cancellationToken = default) => throw new NotSupportedException();

    Task<OverlayResult<TResult>> ShowAsync<TInput, TResult>(PopupAnchorId anchor, TInput input,
        Func<OverlayContext<TInput, TResult>, object> contentFactory, CancellationToken cancellationToken = default);
}

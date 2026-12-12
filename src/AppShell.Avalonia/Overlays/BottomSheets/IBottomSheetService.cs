namespace AppShell.Avalonia.Overlays.BottomSheets;

using System.Runtime.CompilerServices;
using global::AppShell.Avalonia.Overlays.Registration;
using global::AppShell.Avalonia.Overlays.Results;

public interface IBottomSheetService
{
    [OverloadResolutionPriority(-1)]
    Task<OverlayResult<TResult>> ShowAsync<TInput, TResult>(ShellOverlayTarget<TInput, TResult> target, TInput input,
        BottomSheetDetents? detents = null, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();

    Task<OverlayResult<TResult>> ShowAsync<TInput, TResult>(TInput input,
        Func<OverlayContext<TInput, TResult>, object> contentFactory, CancellationToken cancellationToken = default);

    [OverloadResolutionPriority(-1)]
    Task<OverlayResult<TResult>> ShowAsync<TInput, TResult>(TInput input,
        Func<OverlayContext<TInput, TResult>, object> contentFactory, BottomSheetDetents detents,
        CancellationToken cancellationToken = default) => throw new NotSupportedException();

    /// <summary>Selects a configured height on the currently visible bottom sheet.</summary>
    Task<bool> SetDetentAsync(int index, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();
}

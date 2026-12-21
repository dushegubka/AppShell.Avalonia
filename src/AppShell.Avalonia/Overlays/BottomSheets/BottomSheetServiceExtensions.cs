namespace AppShell.Avalonia.Overlays.BottomSheets;

using global::AppShell.Avalonia.Overlays.Registration;
using global::AppShell.Avalonia.Overlays.Results;

public static class BottomSheetServiceExtensions
{
    extension(IBottomSheetService sheets)
    {
        /// <summary>Show a registered bottom sheet using the default detents.</summary>
        public Task<OverlayResult<TResult>> ShowAsync<TInput, TResult>(ShellOverlayTarget<TInput, TResult> target,
            TInput input, CancellationToken cancellationToken) =>
            sheets.ShowAsync(target, input, detents: null, cancellationToken);
    }
}

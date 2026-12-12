namespace AppShell.Avalonia.Overlays;

using System.Runtime.CompilerServices;

public interface IDialogService
{
    [OverloadResolutionPriority(-1)]
    Task<OverlayResult<TResult>> ShowAsync<TInput, TResult>(ShellOverlayTarget<TInput, TResult> target, TInput input,
        CancellationToken cancellationToken = default) => throw new NotSupportedException();

    Task<bool> ConfirmAsync(string message, CancellationToken cancellationToken = default);

    Task<OverlayResult<TResult>> ShowAsync<TInput, TResult>(TInput input,
        Func<OverlayContext<TInput, TResult>, object> contentFactory, CancellationToken cancellationToken = default);
}

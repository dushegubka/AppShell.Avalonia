namespace AppShell.Avalonia.Overlays;

using System.Runtime.CompilerServices;

public interface IModalService
{
    [OverloadResolutionPriority(-1)]
    Task<OverlayResult<TResult>> ShowAsync<TInput, TResult>(ShellOverlayTarget<TInput, TResult> target, TInput input,
        ModalPresentation presentation, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();

    Task<OverlayResult<TResult>> ShowAsync<TInput, TResult>(TInput input,
        Func<OverlayContext<TInput, TResult>, object> contentFactory, ModalPresentation presentation,
        CancellationToken cancellationToken = default);
}

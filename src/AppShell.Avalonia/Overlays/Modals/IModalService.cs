namespace AppShell.Avalonia.Overlays.Modals;

using System.Runtime.CompilerServices;
using global::AppShell.Avalonia.Overlays.Registration;
using global::AppShell.Avalonia.Overlays.Results;

public interface IModalService
{
    /// <summary>The owning window's fallback for calls that omit the presentation.</summary>
    ModalPresentation DefaultPresentation => ModalPresentation.Dialog;

    /// <summary>Show a registered modal using this window's default presentation.</summary>
    [OverloadResolutionPriority(-1)]
    Task<OverlayResult<TResult>> ShowAsync<TInput, TResult>(ShellOverlayTarget<TInput, TResult> target, TInput input,
        CancellationToken cancellationToken = default) =>
        ShowAsync(target, input, DefaultPresentation, cancellationToken);

    /// <summary>Show a modal from a content factory using this window's default presentation.</summary>
    Task<OverlayResult<TResult>> ShowAsync<TInput, TResult>(TInput input,
        Func<OverlayContext<TInput, TResult>, object> contentFactory, CancellationToken cancellationToken = default) =>
        ShowAsync(input, contentFactory, DefaultPresentation, cancellationToken);

    [OverloadResolutionPriority(-1)]
    Task<OverlayResult<TResult>> ShowAsync<TInput, TResult>(ShellOverlayTarget<TInput, TResult> target, TInput input,
        ModalPresentation presentation, CancellationToken cancellationToken = default);

    Task<OverlayResult<TResult>> ShowAsync<TInput, TResult>(TInput input,
        Func<OverlayContext<TInput, TResult>, object> contentFactory, ModalPresentation presentation,
        CancellationToken cancellationToken = default);
}

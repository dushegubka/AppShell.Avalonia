namespace AppShell.Avalonia.Overlays.Dialogs;

using System.Runtime.CompilerServices;
using global::AppShell.Avalonia.Overlays.Registration;
using global::AppShell.Avalonia.Overlays.Results;

public interface IDialogService
{
    [OverloadResolutionPriority(-1)]
    Task<OverlayResult<TResult>> ShowAsync<TInput, TResult>(ShellOverlayTarget<TInput, TResult> target, TInput input,
        CancellationToken cancellationToken = default);

    /// <summary>Returns true only on confirmation. For cancellation, dismissal and unavailable hosts
    /// use ConfirmDetailedAsync to get the full outcome.</summary>
    Task<bool> ConfirmAsync(string message, CancellationToken cancellationToken = default);

    /// <summary>Shows the built-in prompt and preserves the close reason, including HostClosed.</summary>
    Task<OverlayResult<bool>> ConfirmDetailedAsync(string message, CancellationToken cancellationToken = default) =>
        ShowAsync<string, bool>(message, static context => new ConfirmationPrompt(context), cancellationToken);

    Task<OverlayResult<TResult>> ShowAsync<TInput, TResult>(TInput input,
        Func<OverlayContext<TInput, TResult>, object> contentFactory, CancellationToken cancellationToken = default);
}

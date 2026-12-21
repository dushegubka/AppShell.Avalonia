namespace AppShell.Avalonia.Overlays.Results;

using global::AppShell.Avalonia.Overlays.Modals;
using global::AppShell.Avalonia.Overlays.Registration;

public static class OverlayContextExtensions
{
    extension<TInput, TResult>(OverlayContext<TInput, TResult> context)
    {
        /// <summary>Show a registered child and hide its parent until the child closes.</summary>
        public Task<OverlayResult<TChildResult>> ShowChildAsync<TChildInput, TChildResult>(
            ShellOverlayTarget<TChildInput, TChildResult> target, TChildInput input, ModalPresentation presentation,
            CancellationToken cancellationToken) =>
            context.ShowChildAsync(target, input, presentation, ParentModalVisibility.Hide, cancellationToken);
    }
}

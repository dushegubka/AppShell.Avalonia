namespace AppShell.Avalonia.Overlays;

internal sealed partial class OverlayServices
{
    internal Task<OverlayResult<TResult>> ShowChildAsync<TInput, TResult>(
        OverlayPresentation owner, ShellOverlayTarget<TInput, TResult> target, TInput input,
        ModalPresentation presentation, ParentModalVisibility parentVisibility, CancellationToken cancellationToken)
    {
        ValidateModalPresentation(presentation);
        var nested = new NestedModalRequest(owner, parentVisibility, presentation == ModalPresentation.Dialog);
        return ShowRegisteredAsync(target, factory =>
            ShowModalAsync(input, factory, presentation, cancellationToken, nested));
    }

    private Task<OverlayResult<TResult>> ShowModalAsync<TInput, TResult>(
        TInput input, Func<OverlayContext<TInput, TResult>, object> contentFactory,
        ModalPresentation presentation, CancellationToken cancellationToken, NestedModalRequest? nested = null)
    {
        if (nested is null && presentation is ModalPresentation.Fixed fixedPresentation)
        {
            return fixedPresentation.Placement == ModalPlacement.BottomSheet
                ? ((IBottomSheetService)this).ShowAsync(input, contentFactory, cancellationToken)
                : ((IDialogService)this).ShowAsync(input, contentFactory, cancellationToken);
        }

        var anchored = presentation as ModalPresentation.AnchoredAdaptive;
        var adaptive = presentation as ModalPresentation.Adaptive;
        var isBottomSheet = presentation is ModalPresentation.Fixed { Placement: ModalPlacement.BottomSheet };

        return ShowAsync(input, contentFactory, (host, overlay) =>
        {
            overlay.AnchoredPresentation = anchored;
            overlay.AdaptivePresentation = adaptive;
            if (nested is { } child)
            {
                host.ShowChildModal(child.Owner, overlay, child.ParentVisibility, isBottomSheet);
            }
            else
            {
                host.ShowDialog(overlay);
            }
        }, null, cancellationToken, canGuardDismissal: true, canFailAfterShow: anchored is not null, nested: nested);
    }

    private static void ValidateModalPresentation(ModalPresentation presentation)
    {
        ArgumentNullException.ThrowIfNull(presentation);
        switch (presentation)
        {
            case ModalPresentation.AnchoredAdaptive anchored when
                string.IsNullOrWhiteSpace(anchored.Anchor.Value) || !double.IsFinite(anchored.WideMinWidth) ||
                anchored.WideMinWidth <= 0 || !Enum.IsDefined(anchored.Fallback):
            case ModalPresentation.Adaptive adaptive when
                !double.IsFinite(adaptive.WideMinWidth) || adaptive.WideMinWidth <= 0 ||
                !Enum.IsDefined(adaptive.Narrow) || !Enum.IsDefined(adaptive.Wide):
                throw new ArgumentOutOfRangeException(nameof(presentation));
        }
    }

    private readonly record struct NestedModalRequest(
        OverlayPresentation Owner, ParentModalVisibility ParentVisibility, bool IsFixedDialog);
}

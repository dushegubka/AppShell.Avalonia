namespace AppShell.Avalonia.Overlays.Modals;

using BottomSheets;
using Dialogs;
using Hosting;
using Results;

internal static class ModalRequest
{
    internal static Task<OverlayResult<TResult>> ShowAsync<TInput, TResult>(OverlayServices services,
        TInput input, Func<OverlayContext<TInput, TResult>, object> contentFactory,
        ModalPresentation presentation, CancellationToken cancellationToken, NestedModalRequest? nested = null)
    {
        if (nested is null && presentation is ModalPresentation.Fixed fixedPresentation)
        {
            return fixedPresentation.Placement == ModalPlacement.BottomSheet
                ? ((IBottomSheetService)services).ShowAsync(input, contentFactory, cancellationToken)
                : ((IDialogService)services).ShowAsync(input, contentFactory, cancellationToken);
        }

        var anchored = presentation as ModalPresentation.AnchoredAdaptive;
        var adaptive = presentation as ModalPresentation.Adaptive;
        var isBottomSheet = presentation is ModalPresentation.Fixed { Placement: ModalPlacement.BottomSheet };

        return OverlayOperation.ShowAsync(services, input, contentFactory, (host, overlay) =>
        {
            overlay.Modal.Anchored = anchored;
            overlay.Modal.Adaptive = adaptive;
            if (nested is { } child)
            {
                host.Modals.ShowChildModal(child.Owner, overlay, child.ParentVisibility, isBottomSheet);
            }
            else
            {
                host.Modals.ShowDialog(overlay);
            }
        }, null, cancellationToken, OverlayKind.Modal, nested);
    }

    internal static void Validate(ModalPresentation presentation)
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
}

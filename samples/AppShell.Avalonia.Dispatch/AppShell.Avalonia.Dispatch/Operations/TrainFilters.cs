namespace AppShell.Avalonia.Dispatch.Operations;

using global::AppShell.Avalonia.Dispatch.ViewModels.Desk;
using global::AppShell.Avalonia.Navigation.Session;
using global::AppShell.Avalonia.Overlays.Modals;
using global::AppShell.Avalonia.Overlays.Results;

public sealed class TrainFilters
{
    private static readonly ModalPresentation _presentation = new ModalPresentation.AnchoredAdaptive(
        DeskSections.FilterAnchor, 800, ModalPlacement.BottomSheet, FallbackOnAnchorLoss: true);

    private readonly AppShellSession _session;

    public TrainFilters(AppShellSession session)
    {
        _session = session;
    }

    public Task<OverlayResult<RunFilter>> PickAsync(RunFilter filter, CancellationToken token) =>
        _session.Modals.ShowAsync(AppShellOverlays.Filter, filter, _presentation, token);
}

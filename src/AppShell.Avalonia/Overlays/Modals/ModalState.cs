namespace AppShell.Avalonia.Overlays.Modals;

using global::Avalonia.Controls;
using BottomSheets;
using Dismissal;
using Hosting;
using Popups;

internal sealed class ModalState
{
    internal OverlayServices? Services { get; set; }
    internal ModalDismissalGuard? Guard { get; set; }
    internal OverlayPresentation? Parent { get; set; }
    internal Control? ParentFocus { get; set; }
    internal ParentModalVisibility ParentVisibility { get; set; }
    internal bool IsBottomSheet { get; set; }
    internal BottomSheetDetents? Detents { get; set; }
    internal int DetentIndex { get; set; }
    internal ModalPresentation.Adaptive? Adaptive { get; set; }
    internal ModalPresentation.AnchoredAdaptive? Anchored { get; set; }
    internal bool AnchorWasLost { get; set; }
    internal PopupAnchorId? SuspendedAnchor { get; set; }
}

namespace AppShell.Avalonia.Overlays;

using BottomSheets;
using Dialogs;
using Modals;
using Popups;
using Toasts;

/// <summary>Services belonging to a single window, region or page scope.</summary>
public interface IOverlayServices
{
    IDialogService Dialogs { get; }
    IModalService Modals { get; }
    IBottomSheetService BottomSheets { get; }
    IPopupService Popups { get; }
    IToastService Toasts { get; }
}

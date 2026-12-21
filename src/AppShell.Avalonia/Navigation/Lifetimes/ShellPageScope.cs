namespace AppShell.Avalonia.Navigation.Lifetimes;

using global::AppShell.Avalonia.Overlays;
using global::Avalonia.Controls;
using global::AppShell.Avalonia.Overlays.BottomSheets;
using global::AppShell.Avalonia.Overlays.Dialogs;
using global::AppShell.Avalonia.Overlays.Hosting;
using global::AppShell.Avalonia.Overlays.Modals;
using global::AppShell.Avalonia.Overlays.Popups;
using global::AppShell.Avalonia.Overlays.Toasts;

/// <summary>Identifies one page instance and provides overlays owned by that page.</summary>
public sealed class ShellPageScope : IOverlayServices
{
    private readonly CancellationTokenSource _lifetime = new();
    private readonly OverlayServices _overlays;

    internal ShellPageScope(Page page, OverlayServices overlays)
    {
        Page = page;
        _overlays = overlays.ForPage(_lifetime.Token);
    }

    internal Page? Page { get; private set; }

    public IDialogService Dialogs => _overlays;
    public IModalService Modals => _overlays;
    public IBottomSheetService BottomSheets => _overlays;
    public IToastService Toasts => _overlays;
    public IPopupService Popups => _overlays;

    internal void Close()
    {
        Page = null;
        try
        {
            _lifetime.Cancel();
        }
        finally
        {
            _lifetime.Dispose();
        }
    }
}
